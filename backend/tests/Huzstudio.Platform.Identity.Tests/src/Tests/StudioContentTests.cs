using System.Net;
using System.Net.Http.Json;
using Huzstudio.Platform.Identity.AdminApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class StudioContentTests
{
    [TestMethod]
    public void OnlyCatalogFieldsAndSafeDestinationsAreAccepted()
    {
        Assert.IsTrue(StudioEndpoints.Valid("tr", "copy.title.0", "Yeni başlık"));
        Assert.IsFalse(StudioEndpoints.Valid("tr", "links.github", "javascript:bad"));
        Assert.IsFalse(StudioEndpoints.Valid("tr", "images./payments.webp", "data:text/plain,test"));
        Assert.IsFalse(StudioEndpoints.Valid("tr", "site.email", "a@b.com?subject=bad"));
        Assert.IsFalse(StudioEndpoints.Valid("en", "revision", "bad"));
        Assert.IsFalse(StudioEndpoints.Valid("tr", "extra.blog.1234567890123", """["Title","Text","http://example.com"]"""));
        Assert.IsTrue(StudioEndpoints.Valid("tr", "extra.faq.1234567890123", """["Q","A",""]"""));
        Assert.IsTrue(StudioEndpoints.Valid("en", "tech.github.image", "/tech/github.svg"));
        Assert.IsFalse(StudioEndpoints.Valid("tr", "tech.rust.href", "http://example.com"));
        Assert.IsFalse(AdminPermissions.ReadOnly.Contains(AdminPermissions.StudioManage));
    }

    [TestMethod]
    [TestCategory("PostgreSQL")]
    public async Task ContentIsVersionedAndIsolatedByLanguage()
    {
        const string path = "/admin/v1/studio/ru";
        using var anonymous = new AdminAuthFixture();
        using var denied = await anonymous.Client.GetAsync(path);
        Assert.AreEqual(HttpStatusCode.Unauthorized, denied.StatusCode);
        using var root = new AdminAuthFixture(true);
        await root.LoginAsync();
        string etag = await root.ETagAsync(path);
        const string post = "extra.blog.1234567890123";
        var changes = new Dictionary<string, string> { ["copy.title.0"] = "Пример", [post] = """["Title","Text",""]""" };
        using var saved = await root.WriteAsync(HttpMethod.Put, path, changes, etag);
        saved.EnsureSuccessStatusCode();
        using var stale = await root.WriteAsync(HttpMethod.Put, path, changes, etag);
        Assert.AreEqual(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        var published = await anonymous.Client.GetFromJsonAsync<Dictionary<string, string>>("/admin/v1/studio/published/ru");
        Assert.AreEqual("Пример", published!["copy.title.0"]);
        Assert.IsFalse(published.ContainsKey("revision"));
        Assert.AreEqual(changes[post], published[post]);
        using var deleted = await root.WriteAsync(HttpMethod.Put, path, new Dictionary<string, string> { [post] = "" }, await root.ETagAsync(path));
        deleted.EnsureSuccessStatusCode();
        published = await anonymous.Client.GetFromJsonAsync<Dictionary<string, string>>("/admin/v1/studio/published/ru");
        Assert.IsFalse(published!.ContainsKey(post));
        var other = await anonymous.Client.GetFromJsonAsync<Dictionary<string, string>>("/admin/v1/studio/published/en");
        Assert.IsFalse(other!.ContainsKey("copy.title.0"));
    }

    [TestMethod]
    [TestCategory("PostgreSQL")]
    public async Task ContactMessagesArePrivateAndPersisted()
    {
        const string send = "/admin/v1/studio/contact";
        const string inbox = "/admin/v1/studio/messages";
        using var visitor = new AdminAuthFixture();
        string email = $"{Guid.NewGuid():N}@example.org";
        var message = new { language = "tr", email, topic = 1, body = "  Merhaba!  " };
        foreach (var invalid in new[] { message with { body = " " }, message with { topic = 4 },
            message with { email = "invalid" }, message with { body = new string('x', 1201) } })
        {
            using var rejected = await visitor.Client.PostAsJsonAsync(send, invalid);
            Assert.AreEqual(HttpStatusCode.BadRequest, rejected.StatusCode);
        }
        using var saved = await visitor.Client.PostAsJsonAsync(send, message);
        Assert.AreEqual(HttpStatusCode.NoContent, saved.StatusCode);
        using var denied = await visitor.Client.GetAsync(inbox);
        Assert.AreEqual(HttpStatusCode.Unauthorized, denied.StatusCode);
        using var root = new AdminAuthFixture(true);
        await root.LoginAsync();
        var page = await root.Client.GetFromJsonAsync<System.Text.Json.JsonElement>(inbox);
        var row = page.GetProperty("items").EnumerateArray().Single(x => x.GetProperty("email").GetString() == email);
        Assert.AreEqual("Merhaba!", row.GetProperty("body").GetString());
        Assert.AreEqual("Tasarım sistemi", row.GetProperty("subject").GetString());
        Assert.IsFalse((await visitor.Client.GetStringAsync("/admin/v1/studio/published/tr")).Contains(email));
    }
}
