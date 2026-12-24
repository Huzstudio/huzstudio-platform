using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class PublicRegistrationTests
{
    [TestMethod]
    public async Task Registration_and_confirmation_never_issue_a_session_and_owner_finalizes_password()
    {
        using var fixture = new PublicRegistrationFixture();
        using var registered = await fixture.RegisterAsync();
        Assert.AreEqual(HttpStatusCode.Accepted, registered.StatusCode);
        await fixture.AssertNoSessionOrSecretsAsync(registered);
        var pending = await fixture.UserAsync();
        Assert.IsFalse(pending.EmailConfirmed);
        Assert.IsNotNull(pending.PasswordHash);
        Assert.IsFalse(string.Equals(fixture.InitialPassword, pending.PasswordHash, StringComparison.Ordinal));
        var message = await fixture.WaitForMessageAsync();
        if (!OperatingSystem.IsWindows())
        {
            foreach (string file in Directory.EnumerateFiles(fixture.Mailbox, "*.json"))
            {
                Assert.AreEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file));
            }
        }
        await using (var store = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME"))
        {
            var database = store.Services.GetRequiredService<PublicIdentityDbContext>();
            var row = await database.ConfirmationOutbox.SingleAsync(row => row.UserId == message.UserId);
            Assert.IsFalse(row.ProtectedPayload.Contains(message.Token, StringComparison.Ordinal));
            Assert.IsFalse(row.ProtectedPayload.Contains(fixture.Email, StringComparison.Ordinal));
        }
        using var badPassword = await fixture.Client.PostAsJsonAsync("/auth/v1/email-confirmations", new ConfirmEmailRequest(message.UserId, message.Token, "short"));
        Assert.AreEqual(HttpStatusCode.BadRequest, badPassword.StatusCode);
        Assert.IsFalse((await fixture.UserAsync()).EmailConfirmed);
        using var wrong = await fixture.ConfirmAsync(message, "invalid-synthetic-token");
        Assert.AreEqual(HttpStatusCode.BadRequest, wrong.StatusCode);
        using var confirmed = await fixture.ConfirmAsync(message);
        Assert.AreEqual(HttpStatusCode.NoContent, confirmed.StatusCode);
        await fixture.AssertNoSessionOrSecretsAsync(confirmed);
        Assert.IsTrue((await fixture.UserAsync()).EmailConfirmed);
        using var replay = await fixture.ConfirmAsync(message);
        Assert.AreEqual(HttpStatusCode.BadRequest, replay.StatusCode);
        await using (var store = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME"))
        {
            var manager = store.Services.GetRequiredService<UserManager<PublicUser>>();
            var user = (await manager.FindByEmailAsync(fixture.Email))!;
            Assert.IsTrue(await manager.CheckPasswordAsync(user, fixture.FinalPassword));
            Assert.IsFalse(await manager.CheckPasswordAsync(user, fixture.InitialPassword));
            Assert.IsNull(user.ConfirmationTokenHash);
        }
        string log = await File.ReadAllTextAsync(Environment.GetEnvironmentVariable("PUBLIC_LOG_PATH")!);
        Assert.IsFalse(log.Contains(fixture.Email, StringComparison.Ordinal));
        Assert.IsFalse(log.Contains(message.Token, StringComparison.Ordinal));
        Assert.IsFalse(log.Contains(fixture.InitialPassword, StringComparison.Ordinal));
        Assert.IsFalse(log.Contains(fixture.FinalPassword, StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Registration_ignores_client_supplied_confirmation_id_and_roles()
    {
        using var fixture = new PublicRegistrationFixture();
        string suppliedId = Guid.NewGuid().ToString();
        using var response = await fixture.Client.PostAsJsonAsync("/auth/v1/registrations", new
        {
            email = fixture.Email,
            password = fixture.InitialPassword,
            firstName = "Local",
            lastName = "Tester",
            emailConfirmed = true,
            id = suppliedId,
            roles = new[] { "superadmin" },
            confirmationTokenHash = "client-value"
        });
        Assert.AreEqual(HttpStatusCode.Accepted, response.StatusCode);
        var user = await fixture.UserAsync();
        Assert.IsFalse(user.EmailConfirmed);
        Assert.AreNotEqual(suppliedId, user.Id);
        Assert.AreNotEqual("client-value", user.ConfirmationTokenHash);
        await using var store = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME");
        var manager = store.Services.GetRequiredService<UserManager<PublicUser>>();
        Assert.AreEqual(0, (await manager.GetRolesAsync((await manager.FindByEmailAsync(fixture.Email))!)).Count);
        await fixture.AssertNoSessionOrSecretsAsync(response);
    }

    [TestMethod]
    public async Task Resend_is_throttled_and_replaces_the_previous_token()
    {
        using var fixture = new PublicRegistrationFixture();
        using var registered = await fixture.RegisterAsync();
        var old = await fixture.WaitForMessageAsync();
        using var throttled = await fixture.Client.PostAsJsonAsync("/auth/v1/email-confirmations/resend", new ResendConfirmationRequest(fixture.Email));
        Assert.AreEqual(HttpStatusCode.Accepted, throttled.StatusCode);
        var first = await fixture.UserAsync();
        Assert.IsNotNull(first.ConfirmationLastSentAt);
        Assert.AreEqual(1, fixture.Messages().Length);
        await fixture.ChangeUserAsync(user => user.ConfirmationLastSentAt = DateTimeOffset.UtcNow.AddMinutes(-2));
        using var resent = await fixture.Client.PostAsJsonAsync("/auth/v1/email-confirmations/resend", new ResendConfirmationRequest(fixture.Email));
        Assert.AreEqual(HttpStatusCode.Accepted, resent.StatusCode);
        var current = await fixture.WaitForMessageAsync(old.Token);
        using var rejected = await fixture.ConfirmAsync(old);
        Assert.AreEqual(HttpStatusCode.BadRequest, rejected.StatusCode);
        using var accepted = await fixture.ConfirmAsync(current);
        Assert.AreEqual(HttpStatusCode.NoContent, accepted.StatusCode);
    }

    [TestMethod]
    public async Task Concurrent_confirmations_consume_the_challenge_once()
    {
        using var fixture = new PublicRegistrationFixture();
        using var registered = await fixture.RegisterAsync();
        var message = await fixture.WaitForMessageAsync();
        var responses = await Task.WhenAll(fixture.ConfirmAsync(message), fixture.ConfirmAsync(message));
        try
        {
            Assert.AreEqual(1, responses.Count(response => response.StatusCode == HttpStatusCode.NoContent));
            Assert.AreEqual(1, responses.Count(response => response.StatusCode == HttpStatusCode.BadRequest));
        }
        finally { foreach (var response in responses) { response.Dispose(); } }
    }

    [TestMethod]
    public async Task Concurrent_duplicate_registrations_are_generic_and_queue_only_one_message()
    {
        using var fixture = new PublicRegistrationFixture();
        var responses = await Task.WhenAll(fixture.RegisterAsync(), fixture.RegisterAsync());
        try
        {
            foreach (var response in responses)
            {
                Assert.AreEqual(HttpStatusCode.Accepted, response.StatusCode);
                Assert.AreEqual(0, (await response.Content.ReadAsByteArrayAsync()).Length);
            }
        }
        finally { foreach (var response in responses) { response.Dispose(); } }
        var message = await fixture.WaitForMessageAsync();
        await using var store = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME");
        var database = store.Services.GetRequiredService<PublicIdentityDbContext>();
        Assert.AreEqual(1, await database.Users.CountAsync(user => user.NormalizedEmail == fixture.Email.ToUpperInvariant()));
        Assert.AreEqual(1, await database.ConfirmationOutbox.CountAsync(row => row.UserId == message.UserId));
    }

    [TestMethod]
    public async Task Expired_challenge_and_hash_matched_forgery_do_not_confirm_an_account()
    {
        using var fixture = new PublicRegistrationFixture();
        using var registered = await fixture.RegisterAsync();
        var message = await fixture.WaitForMessageAsync();
        await fixture.ChangeUserAsync(user => user.ConfirmationExpiresAt = DateTimeOffset.UtcNow.AddSeconds(-1));
        using var expired = await fixture.ConfirmAsync(message);
        Assert.AreEqual(HttpStatusCode.BadRequest, expired.StatusCode);
        string forged = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        await fixture.ChangeUserAsync(user =>
        {
            user.ConfirmationExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5);
            user.ConfirmationTokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(forged)));
        });
        using var rejected = await fixture.ConfirmAsync(message, forged);
        Assert.AreEqual(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.IsFalse((await fixture.UserAsync()).EmailConfirmed);
    }

    [TestMethod]
    public async Task Delivery_failure_keeps_the_encrypted_outbox_pending_until_retry()
    {
        using var fixture = new PublicRegistrationFixture();
        List<string> blockers = [];
        try
        {
            while (Directory.EnumerateFiles(fixture.Mailbox, "*.json").Count() < 100)
            {
                string file = Path.Combine(fixture.Mailbox, "blocker-" + Guid.NewGuid().ToString("N") + ".json");
                await File.WriteAllTextAsync(file, "{}");
                blockers.Add(file);
            }
            using var registered = await fixture.RegisterAsync();
            Assert.AreEqual(HttpStatusCode.Accepted, registered.StatusCode);
            await Task.Delay(1500);
            await using var store = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME");
            var database = store.Services.GetRequiredService<PublicIdentityDbContext>();
            var user = await fixture.UserAsync();
            var row = await database.ConfirmationOutbox.SingleAsync(row => row.UserId == user.Id);
            Assert.IsNull(row.DeliveredAt);
            Assert.AreEqual(0, fixture.Messages().Length);
        }
        finally { foreach (string file in blockers) { File.Delete(file); } }
        Assert.IsNotNull(await fixture.WaitForMessageAsync());
    }

    [TestMethod]
    public async Task Invalid_input_unknown_resend_and_admin_routes_do_not_leak_or_open_access()
    {
        using var fixture = new PublicRegistrationFixture();
        using var invalid = await fixture.Client.PostAsJsonAsync("/auth/v1/registrations", new RegisterRequest(fixture.Email, "short-private"));
        Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.IsFalse((await invalid.Content.ReadAsStringAsync()).Contains("short-private", StringComparison.Ordinal));
        using var unknown = await fixture.Client.PostAsJsonAsync("/auth/v1/email-confirmations/resend", new ResendConfirmationRequest(fixture.Email));
        Assert.AreEqual(HttpStatusCode.Accepted, unknown.StatusCode);
        Assert.AreEqual(0, (await unknown.Content.ReadAsByteArrayAsync()).Length);
        using var get = await fixture.Client.GetAsync("/auth/v1/email-confirmations");
        Assert.AreEqual(HttpStatusCode.MethodNotAllowed, get.StatusCode);
        using var admin = new HttpClient { BaseAddress = new Uri(Environment.GetEnvironmentVariable("ADMIN_BASE_URL")!) };
        using var adminRegistration = await admin.PostAsJsonAsync("/auth/v1/registrations", new RegisterRequest(fixture.Email, fixture.InitialPassword));
        Assert.AreEqual(HttpStatusCode.NotFound, adminRegistration.StatusCode);
        using var adminConfirm = await admin.PostAsJsonAsync("/auth/v1/email-confirmations", new ConfirmEmailRequest(Guid.NewGuid().ToString(), "fake", fixture.FinalPassword));
        Assert.AreEqual(HttpStatusCode.NotFound, adminConfirm.StatusCode);
        foreach (string path in new[] { "/login" })
        {
            using var closed = await fixture.Client.PostAsJsonAsync(path, new { email = fixture.Email });
            Assert.AreEqual(HttpStatusCode.NotFound, closed.StatusCode);
        }
        Assert.AreEqual(0, fixture.Messages().Length);
    }
}
