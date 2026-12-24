using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SkiaSharp;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class AccountLifecycleTests
{
    [TestMethod]
    public async Task Freeze_revokes_access_and_only_successful_login_reactivates()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync();
        using var wrong = await fixture.Client.PostAsJsonAsync("/auth/v1/account/freeze", new AccountLifecycleRequest("incorrect-password-value"));
        Assert.AreEqual(HttpStatusCode.BadRequest, wrong.StatusCode);
        using var frozen = await fixture.Client.PostAsJsonAsync("/auth/v1/account/freeze", new AccountLifecycleRequest(fixture.Password));
        Assert.AreEqual(HttpStatusCode.NoContent, frozen.StatusCode);
        using var denied = await fixture.Client.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.Unauthorized, denied.StatusCode);
        await fixture.LoginAsync();
        using var status = await fixture.Client.GetAsync("/auth/v1/account"); Assert.AreEqual(HttpStatusCode.OK, status.StatusCode);
        var data = await status.Content.ReadFromJsonAsync<JsonElement>(); Assert.IsFalse(data.GetProperty("frozen").GetBoolean());
    }

    [TestMethod]
    public async Task Deletion_waits_fourteen_days_failed_login_does_not_cancel_and_deadline_blocks_login()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync();
        using var profile = await fixture.Client.GetAsync("/auth/v1/profile");
        string id = (await profile.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("userId").GetString()!;
        fixture.Client.DefaultRequestHeaders.IfMatch.Add(profile.Headers.ETag!);
        using var bitmap = new SKBitmap(16, 16); bitmap.Erase(SKColors.Coral);
        using var image = SKImage.FromBitmap(bitmap); using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        using var uploaded = await fixture.Client.PutAsJsonAsync("/auth/v1/profile/photo", new PhotoRequest(Convert.ToBase64String(png.ToArray())));
        Assert.AreEqual(HttpStatusCode.NoContent, uploaded.StatusCode);
        using var queued = await fixture.Client.PostAsJsonAsync("/auth/v1/account/deletion", new AccountLifecycleRequest(fixture.Password));
        Assert.AreEqual(HttpStatusCode.NoContent, queued.StatusCode);
        await using var store = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME");
        var database = store.Services.GetRequiredService<PublicIdentityDbContext>();
        var user = await database.Users.SingleAsync(row => row.Id == id);
        string? photoKey = await database.Profiles.Where(row => row.UserId == id).Select(row => row.PhotoKey).SingleAsync();
        Assert.IsNotNull(photoKey);
        Assert.AreEqual(TimeSpan.FromDays(14), user.DeletionScheduledAt - user.DeletionRequestedAt);
        await fixture.CsrfAsync();
        using var failed = await fixture.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(fixture.Registration.Email, "wrong-password-value"));
        Assert.AreEqual(HttpStatusCode.Unauthorized, failed.StatusCode);
        await database.Entry(user).ReloadAsync(); Assert.IsNotNull(user.DeletionScheduledAt);
        await fixture.LoginAsync(); await database.Entry(user).ReloadAsync(); Assert.IsNull(user.DeletionScheduledAt);
        using var again = await fixture.Client.PostAsJsonAsync("/auth/v1/account/deletion", new AccountLifecycleRequest(fixture.Password));
        Assert.AreEqual(HttpStatusCode.NoContent, again.StatusCode);
        await database.Users.Where(row => row.Id == id).ExecuteUpdateAsync(set => set.SetProperty(row => row.DeletionScheduledAt, DateTimeOffset.UtcNow.AddSeconds(-1)));
        await fixture.CsrfAsync();
        using var expired = await fixture.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(fixture.Registration.Email, fixture.Password));
        Assert.AreEqual(HttpStatusCode.Unauthorized, expired.StatusCode);
        // The periodic worker must actually erase the user, not merely mark it disabled.
        for (int attempt = 0; attempt < 75 && await database.Users.AnyAsync(row => row.Id == id); attempt++) { await Task.Delay(1000); }
        Assert.IsFalse(await database.Users.AnyAsync(row => row.Id == id));
        Assert.IsFalse(await database.Profiles.AnyAsync(row => row.UserId == id));
        Assert.IsFalse(await database.Sessions.AnyAsync(row => row.UserId == id));
        Assert.IsFalse(await database.MailMessages.AnyAsync(row => row.UserId == id));
        Assert.IsTrue(await database.PhotoObjects.AnyAsync(row => row.Key == photoKey && row.PendingDelete));
    }
}
