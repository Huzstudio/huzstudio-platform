using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Huzstudio.Platform.Identity.AdminApi;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class PublicDirectoryIntegrationTests
{
    [TestMethod]
    public async Task DirectoryRequiresAdminPermissionAndReturnsOnlyMinimalPublicProfile()
    {
        using var user = new PublicAuthFixture(); await user.RegisterAsync(); await user.LoginAsync();
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var response = await root.Client.GetAsync("/admin/v1/users?search=" + Uri.EscapeDataString(user.Registration.Email));
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PublicDirectoryPage>(); Assert.HasCount(1, page!.Items); Assert.AreEqual(user.Registration.Email, page.Items[0].Email);
        string json = await response.Content.ReadAsStringAsync();
        foreach (string field in new[] { "passwordHash", "securityStamp", "birthDate", "phoneNumber", "token", "district" }) { Assert.IsFalse(json.Contains(field, StringComparison.OrdinalIgnoreCase)); }
        string role = await root.RoleAsync(AdminPermissions.OverviewRead);
        using var limited = new AdminAuthFixture(); await root.InviteAsync(limited, role); await limited.AcceptAsync(); await limited.LoginAsync();
        using var denied = await limited.Client.GetAsync("/admin/v1/users"); Assert.AreEqual(HttpStatusCode.Forbidden, denied.StatusCode);
        using var direct = await user.Client.GetAsync("/internal/admin/v1/users"); Assert.AreEqual(HttpStatusCode.Unauthorized, direct.StatusCode);
        var tokens = await user.TokensAsync(); user.Client.DefaultRequestHeaders.Authorization = new("Bearer", tokens.GetProperty("access_token").GetString());
        using var bearer = await user.Client.GetAsync("/internal/admin/v1/users"); Assert.AreEqual(HttpStatusCode.Unauthorized, bearer.StatusCode);
    }
    [TestMethod]
    public async Task DirectoryCursorCannotCrossSearchAndPaginationHasNoOverlap()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var first = await root.Client.GetAsync("/admin/v1/users?pageSize=1"); Assert.AreEqual(HttpStatusCode.OK, first.StatusCode);
        var page = await first.Content.ReadFromJsonAsync<PublicDirectoryPage>(); Assert.IsNotNull(page!.NextCursor);
        using var second = await root.Client.GetAsync("/admin/v1/users?pageSize=1&cursor=" + Uri.EscapeDataString(page.NextCursor));
        Assert.AreEqual(HttpStatusCode.OK, second.StatusCode); var next = await second.Content.ReadFromJsonAsync<PublicDirectoryPage>(); Assert.AreNotEqual(page.Items[0].Id, next!.Items[0].Id);
        using var tampered = await root.Client.GetAsync("/admin/v1/users?cursor=bad"); Assert.AreEqual(HttpStatusCode.BadRequest, tampered.StatusCode);
        using var search = await root.Client.GetAsync("/admin/v1/users?search=other&cursor=" + Uri.EscapeDataString(page.NextCursor)); Assert.AreEqual(HttpStatusCode.BadRequest, search.StatusCode);
    }
}
