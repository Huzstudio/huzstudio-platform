using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class PublicUserSupportTests
{
    [TestMethod]
    public async Task SupportReadsArePermissionSeparatedAndPhotoRemovalRequiresCurrentVersion()
    {
        using var user = new PublicAuthFixture(); await user.RegisterAsync(); await user.LoginAsync();
        var identity = await user.Registration.UserAsync();
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        string path = "/admin/v1/users/" + identity.Id;
        using var security = await root.Client.GetAsync(path + "/security");
        Assert.AreEqual(HttpStatusCode.OK, security.StatusCode);
        var data = await security.Content.ReadFromJsonAsync<JsonElement>();
        Assert.IsTrue(data.GetProperty("emailConfirmed").GetBoolean());
        Assert.IsFalse(data.GetProperty("mfaEnabled").GetBoolean());
        Assert.AreEqual(1, data.GetProperty("activeSessions").GetInt32());
        Assert.AreEqual(5, data.EnumerateObject().Count());
        string initial = await root.ETagAsync(path + "/media");
        using var profile = await user.Client.GetAsync("/auth/v1/profile");
        user.Client.DefaultRequestHeaders.IfMatch.Add(profile.Headers.ETag!);
        using var bitmap = new SKBitmap(32, 32); bitmap.Erase(SKColors.Coral);
        using var image = SKImage.FromBitmap(bitmap); using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        using var uploaded = await user.Client.PutAsJsonAsync("/auth/v1/profile/photo", new PhotoRequest(Convert.ToBase64String(png.ToArray())));
        Assert.AreEqual(HttpStatusCode.NoContent, uploaded.StatusCode);
        using var photo = await root.Client.GetAsync(path + "/photo");
        Assert.AreEqual(HttpStatusCode.OK, photo.StatusCode);
        Assert.AreEqual("image/webp", photo.Content.Headers.ContentType?.MediaType);
        Assert.IsTrue((await photo.Content.ReadAsByteArrayAsync()).Length <= 262144);
        using var missing = await root.WriteAsync(HttpMethod.Delete, path + "/photo", null, null);
        Assert.AreEqual(428, (int)missing.StatusCode, "Actual: " + (int)missing.StatusCode);
        using var stale = await root.WriteAsync(HttpMethod.Delete, path + "/photo", null, initial);
        Assert.AreEqual(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        using var viewer = new AdminAuthFixture();
        string role = await root.RoleAsync("platform.users.security.read");
        await root.InviteAsync(viewer, role); await viewer.AcceptAsync(); await viewer.LoginAsync();
        using var allowed = await viewer.Client.GetAsync(path + "/security"); Assert.AreEqual(HttpStatusCode.OK, allowed.StatusCode);
        foreach (string suffix in new[] { "", "/media", "/photo" })
        {
            using var denied = await viewer.Client.GetAsync(path + suffix); Assert.AreEqual(HttpStatusCode.Forbidden, denied.StatusCode);
        }
        using var deniedWrite = await viewer.WriteAsync(HttpMethod.Delete, path + "/photo", null, await root.ETagAsync(path + "/media"));
        Assert.AreEqual(HttpStatusCode.Forbidden, deniedWrite.StatusCode);
        using var removed = await root.WriteAsync(HttpMethod.Delete, path + "/photo", null, await root.ETagAsync(path + "/media"));
        Assert.AreEqual(HttpStatusCode.NoContent, removed.StatusCode);
        using var gone = await user.Client.GetAsync("/auth/v1/profile/photo"); Assert.AreEqual(HttpStatusCode.NotFound, gone.StatusCode);
        using var after = await root.Client.GetAsync(path + "/media");
        Assert.IsFalse((await after.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("hasPhoto").GetBoolean());
    }
}
