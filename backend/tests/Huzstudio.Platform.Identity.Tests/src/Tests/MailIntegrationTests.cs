using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class MailIntegrationTests
{
    [TestMethod]
    public async Task ScheduledMailIsEncryptedIdempotentVersionedAndCancellable()
    {
        using var user = new PublicAuthFixture(); await user.RegisterAsync();
        var identity = await user.Registration.UserAsync();
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        var request = new MailSendRequest(Guid.NewGuid(), "Synthetic scheduled notice", "Private operational content", "selected", [identity.Id], DateTimeOffset.UtcNow.AddHours(1));
        using var sent = await root.Client.PostAsJsonAsync("/admin/v1/mail/messages", request); Assert.AreEqual(HttpStatusCode.Accepted, sent.StatusCode);
        using var replay = await root.Client.PostAsJsonAsync("/admin/v1/mail/messages", request); Assert.AreEqual(HttpStatusCode.OK, replay.StatusCode);
        using var mismatch = await root.Client.PostAsJsonAsync("/admin/v1/mail/messages", request with { Body = "Different content" }); Assert.AreEqual(HttpStatusCode.Conflict, mismatch.StatusCode);
        await using var store = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME");
        var database = store.Services.GetRequiredService<PublicIdentityDbContext>();
        var message = await database.MailMessages.SingleAsync(row => row.BatchId == request.RequestId);
        Assert.AreEqual("queued", message.Status); Assert.AreEqual(0, message.Attempts);
        Assert.IsNotNull(request.Body); Assert.IsNotNull(message.ProtectedBody); Assert.IsFalse(message.ProtectedBody.Contains(request.Body, StringComparison.Ordinal));
        using var history = await root.Client.GetAsync("/admin/v1/mail/messages?search=" + Uri.EscapeDataString(user.Registration.Email));
        Assert.AreEqual(HttpStatusCode.OK, history.StatusCode);
        string metadata = await history.Content.ReadAsStringAsync(); Assert.IsFalse(metadata.Contains(request.Body, StringComparison.Ordinal)); Assert.IsFalse(metadata.Contains("protectedBody", StringComparison.OrdinalIgnoreCase));
        string path = "/admin/v1/mail/messages/" + message.Id + "/cancel";
        using var missing = await root.WriteAsync(HttpMethod.Post, path, null, null); Assert.AreEqual(428, (int)missing.StatusCode);
        using var stale = await root.WriteAsync(HttpMethod.Post, path, null, "\"" + Guid.NewGuid() + "\""); Assert.AreEqual(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        using var cancelled = await root.WriteAsync(HttpMethod.Post, path, null, "\"" + message.Version + "\""); Assert.AreEqual(HttpStatusCode.NoContent, cancelled.StatusCode);
        await database.Entry(message).ReloadAsync(); Assert.AreEqual("cancelled", message.Status); Assert.IsNull(message.ProtectedBody);
    }
    [TestMethod]
    public async Task MailBoundaryRejectsViewerPendingRecipientsAndMalformedCursor()
    {
        using var pending = new PublicAuthFixture(); await pending.RegisterAsync(false); var identity = await pending.Registration.UserAsync();
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var rejected = await root.Client.PostAsJsonAsync("/admin/v1/mail/messages", new MailSendRequest(Guid.NewGuid(), "Notice", "Content", "selected", [identity.Id], null)); Assert.AreEqual(HttpStatusCode.Conflict, rejected.StatusCode);
        using var cursor = await root.Client.GetAsync("/admin/v1/mail/messages?cursor=invalid"); Assert.AreEqual(HttpStatusCode.BadRequest, cursor.StatusCode);
        using var viewer = new AdminAuthFixture(); await root.InviteAsync(viewer, "00000000-0000-0000-0000-000000000002"); await viewer.AcceptAsync(); await viewer.LoginAsync();
        using var denied = await viewer.Client.GetAsync("/admin/v1/mail/messages"); Assert.AreEqual(HttpStatusCode.Forbidden, denied.StatusCode);
        using var deniedWrite = await viewer.Client.PostAsJsonAsync("/admin/v1/mail/messages", new { }); Assert.AreEqual(HttpStatusCode.Forbidden, deniedWrite.StatusCode);
        using var anonymous = await pending.Client.GetAsync("/internal/admin/v1/mail/overview"); Assert.AreEqual(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }
    [TestMethod]
    public async Task ImmediateDeliveryAndAutomaticHistoryNeverExposeSecurityTokens()
    {
        using var user = new PublicAuthFixture(); await user.RegisterAsync(); var identity = await user.Registration.UserAsync();
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        var request = new MailSendRequest(Guid.NewGuid(), "Immediate notice", "Synthetic content", "selected", [identity.Id], null);
        using var sent = await root.Client.PostAsJsonAsync("/admin/v1/mail/messages", request); Assert.AreEqual(HttpStatusCode.Accepted, sent.StatusCode);
        bool accepted = false;
        for (int attempt = 0; attempt < 80; attempt++)
        {
            await using var store = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME");
            var row = await store.Services.GetRequiredService<PublicIdentityDbContext>().MailMessages.SingleAsync(row => row.BatchId == request.RequestId);
            if (row.Status == "accepted") { Assert.IsNull(row.ProtectedBody); Assert.AreEqual(1, row.Attempts); accepted = true; break; }
            await Task.Delay(100);
        }
        Assert.IsTrue(accepted, "Local delivery must complete.");
        using var history = await root.Client.GetAsync("/admin/v1/mail/messages?purpose=confirmation&search=" + user.Registration.Email);
        var page = await history.Content.ReadFromJsonAsync<JsonElement>(); Assert.IsTrue(page.GetProperty("items").GetArrayLength() > 0);
        string metadata = page.ToString(); foreach (var message in user.Registration.Messages()) { Assert.IsFalse(metadata.Contains(message.Token, StringComparison.Ordinal)); }
    }
    [TestMethod]
    public async Task FailedEnvelopeDoesNotBlockOthersAndRetryUsesCurrentVersion()
    {
        using var user = new PublicAuthFixture(); await user.RegisterAsync(); var identity = await user.Registration.UserAsync();
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        var request = new MailSendRequest(Guid.NewGuid(), "Isolated failure", "Operational content", "selected", [identity.Id], DateTimeOffset.UtcNow.AddHours(1));
        using var sent = await root.Client.PostAsJsonAsync("/admin/v1/mail/messages", request); Assert.AreEqual(HttpStatusCode.Accepted, sent.StatusCode);
        Guid failedId;
        await using (var store = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME"))
        {
            var database = store.Services.GetRequiredService<PublicIdentityDbContext>();
            var row = await database.MailMessages.SingleAsync(row => row.BatchId == request.RequestId); failedId = row.Id;
            row.ProtectedBody = "invalid-protected-envelope"; row.Attempts = 4; row.NextAttemptAt = DateTimeOffset.UtcNow; await database.SaveChangesAsync();
        }
        Guid healthyBatch = Guid.NewGuid();
        using var healthy = await root.Client.PostAsJsonAsync("/admin/v1/mail/messages", request with { RequestId = healthyBatch, ScheduledAt = null }); Assert.AreEqual(HttpStatusCode.Accepted, healthy.StatusCode);
        Guid version = Guid.Empty;
        for (int attempt = 0; attempt < 100; attempt++)
        {
            await using var store = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME"); var database = store.Services.GetRequiredService<PublicIdentityDbContext>();
            var failed = await database.MailMessages.SingleAsync(row => row.Id == failedId);
            var accepted = await database.MailMessages.SingleAsync(row => row.BatchId == healthyBatch);
            if (failed.Status == "failed" && accepted.Status == "accepted") { version = failed.Version; Assert.AreEqual("transport_unavailable", failed.LastError); break; }
            await Task.Delay(100);
        }
        Assert.AreNotEqual(Guid.Empty, version, "A failed envelope must not block another recipient.");
        using var retried = await root.WriteAsync(HttpMethod.Post, "/admin/v1/mail/messages/" + failedId + "/retry", null, "\"" + version + "\""); Assert.AreEqual(HttpStatusCode.NoContent, retried.StatusCode);
        using var stale = await root.WriteAsync(HttpMethod.Post, "/admin/v1/mail/messages/" + failedId + "/retry", null, "\"" + version + "\""); Assert.AreEqual(HttpStatusCode.PreconditionFailed, stale.StatusCode);
    }

}
