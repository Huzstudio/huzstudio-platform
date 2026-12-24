using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Huzstudio.Platform.Identity.AdminApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class AdminAccessIntegrationTests
{
    [TestMethod]
    public async Task AnonymousAndPublicCredentialsCannotEnterAdministration()
    {
        using var anonymous = new AdminAuthFixture();
        foreach (string path in new[] { "/admin/v1/overview", "/admin/v1/roles", "/admin-auth/v1/me" })
        { using var response = await anonymous.Client.GetAsync(path); Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode); }
        using var missingCsrf = await anonymous.Client.PostAsJsonAsync("/admin-auth/v1/sessions", new AdminLoginRequest(anonymous.Email, anonymous.Password));
        Assert.AreEqual(HttpStatusCode.BadRequest, missingCsrf.StatusCode);
        using var signup = await anonymous.Client.PostAsJsonAsync("/admin-auth/v1/registrations", new { }); Assert.AreEqual(HttpStatusCode.NotFound, signup.StatusCode);
        using var publicUser = new PublicAuthFixture(); await publicUser.RegisterAsync(); await publicUser.LoginAsync();
        var tokens = await publicUser.TokensAsync();
        anonymous.Client.DefaultRequestHeaders.Authorization = new("Bearer", tokens.GetProperty("access_token").GetString());
        using var rejected = await anonymous.Client.GetAsync("/admin/v1/overview"); Assert.AreEqual(HttpStatusCode.Unauthorized, rejected.StatusCode);
        anonymous.Client.DefaultRequestHeaders.Authorization = null;
        anonymous.Email = publicUser.Registration.Email; anonymous.Password = publicUser.Password;
        using var denied = await anonymous.TryLoginAsync(); Assert.AreEqual(HttpStatusCode.Unauthorized, denied.StatusCode);
    }
    [TestMethod]
    public async Task InvitationIsSingleUseAndViewerCannotWrite()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var viewer = new AdminAuthFixture(); await root.InviteAsync(viewer, AdminSecurityPolicy.ViewerRole);
        using var pending = await viewer.TryLoginAsync(); Assert.AreEqual(HttpStatusCode.Unauthorized, pending.StatusCode);
        var invitation = await viewer.MessageAsync("invitation"); await viewer.AcceptAsync();
        using var replay = await viewer.Client.PostAsJsonAsync("/admin-auth/v1/invitations/accept", new AdminChallengeRequest(viewer.UserId, invitation.Token, viewer.Password));
        Assert.AreEqual(HttpStatusCode.BadRequest, replay.StatusCode);
        await viewer.LoginAsync();
        using var overview = await viewer.Client.GetAsync("/admin/v1/overview"); Assert.AreEqual(HttpStatusCode.OK, overview.StatusCode);
        using var denied = await viewer.Client.PostAsJsonAsync("/admin/v1/roles", new AdminRoleRequest("ForbiddenRole", "test", []));
        Assert.AreEqual(HttpStatusCode.Forbidden, denied.StatusCode);
        using var me = await viewer.Client.GetAsync("/admin-auth/v1/me");
        var body = await me.Content.ReadFromJsonAsync<AdminMeResponse>(); Assert.IsFalse(body!.Administrator.IsRoot); Assert.HasCount(5, body.Permissions);
    }
    [TestMethod]
    public async Task RootAndBuiltInRolesAreProtectedFromHttpMutation()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        string path = "/admin/v1/administrators/" + root.UserId;
        string etag = await root.ETagAsync(path);
        using var disable = await root.WriteAsync(HttpMethod.Put, path + "/status", new { disabled = true }, etag); Assert.AreEqual(HttpStatusCode.Forbidden, disable.StatusCode);
        using var roles = await root.WriteAsync(HttpMethod.Put, path + "/roles", new { roleIds = new[] { AdminSecurityPolicy.ViewerRole } }, etag); Assert.AreEqual(HttpStatusCode.Forbidden, roles.StatusCode);
        using var target = new AdminAuthFixture();
        using var grant = await root.Client.PostAsJsonAsync("/admin/v1/administrators", new InviteAdministratorRequest(target.Email, "test", "test", [AdminSecurityPolicy.RootRole]));
        Assert.AreEqual(HttpStatusCode.Forbidden, grant.StatusCode);
        string rolePath = "/admin/v1/roles/" + AdminSecurityPolicy.ManagerRole;
        using var edit = await root.WriteAsync(HttpMethod.Put, rolePath + "/permissions", new { description = "test", permissions = Array.Empty<string>() }, await root.ETagAsync(rolePath));
        Assert.AreEqual(HttpStatusCode.Forbidden, edit.StatusCode);
    }
    [TestMethod]
    public async Task LimitedRoleManagerCannotGrantBeyondOwnPermissionsOrEditOwnRole()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        string role = await root.RoleAsync(AdminPermissions.RolesRead, AdminPermissions.RolesManage);
        using var manager = new AdminAuthFixture(); await root.InviteAsync(manager, role); await manager.AcceptAsync(); await manager.LoginAsync();
        using var escalation = await manager.Client.PostAsJsonAsync("/admin/v1/roles", new AdminRoleRequest("Escalation" + Guid.NewGuid().ToString("N"), "test", [AdminPermissions.OverviewRead]));
        Assert.AreEqual(HttpStatusCode.Forbidden, escalation.StatusCode);
        string path = "/admin/v1/roles/" + role;
        using var self = await manager.WriteAsync(HttpMethod.Put, path + "/permissions", new { description = "test", permissions = new[] { AdminPermissions.RolesRead } }, await manager.ETagAsync(path));
        Assert.AreEqual(HttpStatusCode.Forbidden, self.StatusCode);
        _ = await manager.RoleAsync(AdminPermissions.RolesRead);
    }
    [TestMethod]
    public async Task RoleAssignmentsUsePreconditionsAndRevokeSessions()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var user = new AdminAuthFixture(); await root.InviteAsync(user, AdminSecurityPolicy.ViewerRole); await user.AcceptAsync(); await user.LoginAsync();
        string path = "/admin/v1/administrators/" + user.UserId;
        string etag = await root.ETagAsync(path);
        using var missing = await root.WriteAsync(HttpMethod.Put, path + "/roles", new { roleIds = Array.Empty<string>() }, null); Assert.AreEqual((HttpStatusCode)428, missing.StatusCode);
        var writes = await Task.WhenAll(root.WriteAsync(HttpMethod.Put, path + "/roles", new { roleIds = Array.Empty<string>() }, etag), root.WriteAsync(HttpMethod.Put, path + "/roles", new { roleIds = Array.Empty<string>() }, etag));
        try { CollectionAssert.AreEquivalent(new[] { HttpStatusCode.NoContent, HttpStatusCode.PreconditionFailed }, writes.Select(row => row.StatusCode).ToArray()); }
        finally { foreach (var response in writes) { response.Dispose(); } }
        using var revoked = await user.Client.GetAsync("/admin-auth/v1/me"); Assert.AreEqual(HttpStatusCode.Unauthorized, revoked.StatusCode);
        await user.LoginAsync(); using var denied = await user.Client.GetAsync("/admin/v1/overview"); Assert.AreEqual(HttpStatusCode.Forbidden, denied.StatusCode);
    }
    [TestMethod]
    public async Task CustomRoleChangesRevokeMembersAndAssignedRolesCannotBeDeleted()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        string role = await root.RoleAsync(AdminPermissions.OverviewRead);
        using var user = new AdminAuthFixture(); await root.InviteAsync(user, role); await user.AcceptAsync(); await user.LoginAsync();
        string path = "/admin/v1/roles/" + role;
        using var assigned = await root.WriteAsync(HttpMethod.Delete, path, null, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.Conflict, assigned.StatusCode);
        using var changed = await root.WriteAsync(HttpMethod.Put, path + "/permissions", new { description = "changed", permissions = Array.Empty<string>() }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, changed.StatusCode);
        using var revoked = await user.Client.GetAsync("/admin-auth/v1/me"); Assert.AreEqual(HttpStatusCode.Unauthorized, revoked.StatusCode);
        string userPath = "/admin/v1/administrators/" + user.UserId;
        using var unassign = await root.WriteAsync(HttpMethod.Put, userPath + "/roles", new { roleIds = Array.Empty<string>() }, await root.ETagAsync(userPath)); Assert.AreEqual(HttpStatusCode.NoContent, unassign.StatusCode);
        using var deleted = await root.WriteAsync(HttpMethod.Delete, path, null, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, deleted.StatusCode);
    }
    [TestMethod]
    public async Task DisableAndPasswordRecoveryRevokeSessionsWithoutAutomaticLogin()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var user = new AdminAuthFixture(); await root.InviteAsync(user, AdminSecurityPolicy.ViewerRole); await user.AcceptAsync(); await user.LoginAsync();
        string path = "/admin/v1/administrators/" + user.UserId;
        using var disabled = await root.WriteAsync(HttpMethod.Put, path + "/status", new { disabled = true }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, disabled.StatusCode);
        using var revoked = await user.Client.GetAsync("/admin-auth/v1/me"); Assert.AreEqual(HttpStatusCode.Unauthorized, revoked.StatusCode);
        using var blocked = await user.TryLoginAsync(); Assert.AreEqual(HttpStatusCode.Unauthorized, blocked.StatusCode);
        using var enabled = await root.WriteAsync(HttpMethod.Put, path + "/status", new { disabled = false }, await root.ETagAsync(path)); Assert.AreEqual(HttpStatusCode.NoContent, enabled.StatusCode);
        await user.LoginAsync();
        using var reset = await user.Client.PostAsJsonAsync("/admin-auth/v1/password-resets", new { email = user.Email }); Assert.AreEqual(HttpStatusCode.Accepted, reset.StatusCode);
        var message = await user.MessageAsync("password-reset");
        user.Password = "Reset!9-" + Guid.NewGuid().ToString("N");
        using var completed = await user.Client.PostAsJsonAsync("/admin-auth/v1/password-resets/complete", new AdminChallengeRequest(user.UserId, message.Token, user.Password));
        Assert.AreEqual(HttpStatusCode.NoContent, completed.StatusCode); Assert.IsFalse(completed.Headers.Contains("Set-Cookie"));
        using var invalidated = await user.Client.GetAsync("/admin-auth/v1/me"); Assert.AreEqual(HttpStatusCode.Unauthorized, invalidated.StatusCode);
        using var replay = await user.Client.PostAsJsonAsync("/admin-auth/v1/password-resets/complete", new AdminChallengeRequest(user.UserId, message.Token, user.Password)); Assert.AreEqual(HttpStatusCode.BadRequest, replay.StatusCode);
        await user.LoginAsync();
        using var change = await user.Client.PostAsJsonAsync("/admin-auth/v1/password-changes", new AdminPasswordChangeRequest(user.Password, "Changed!9-" + Guid.NewGuid().ToString("N"))); Assert.AreEqual(HttpStatusCode.NoContent, change.StatusCode);
        using var signedOut = await user.Client.GetAsync("/admin-auth/v1/me"); Assert.AreEqual(HttpStatusCode.Unauthorized, signedOut.StatusCode);
    }
    [TestMethod]
    public async Task PaginationRejectsTamperingAndCrossPurposeCursors()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var first = await root.Client.GetAsync("/admin/v1/roles?pageSize=1"); Assert.AreEqual(HttpStatusCode.OK, first.StatusCode);
        var body = await first.Content.ReadFromJsonAsync<JsonElement>(); string cursor = body.GetProperty("nextCursor").GetString()!;
        using var second = await root.Client.GetAsync("/admin/v1/roles?pageSize=1&cursor=" + Uri.EscapeDataString(cursor)); Assert.AreEqual(HttpStatusCode.OK, second.StatusCode);
        var next = await second.Content.ReadFromJsonAsync<JsonElement>(); Assert.AreNotEqual(body.GetProperty("items")[0].GetProperty("id").GetString(), next.GetProperty("items")[0].GetProperty("id").GetString());
        foreach (string query in new[] { "/admin/v1/roles?pageSize=101", "/admin/v1/roles?cursor=invalid", "/admin/v1/audit-events?cursor=" + Uri.EscapeDataString(cursor) })
        { using var invalid = await root.Client.GetAsync(query); Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode); }
        using var audit = await root.Client.GetAsync("/admin/v1/audit-events?pageSize=100"); Assert.AreEqual(HttpStatusCode.OK, audit.StatusCode);
        string payload = await audit.Content.ReadAsStringAsync(); Assert.IsFalse(payload.Contains(root.Email, StringComparison.Ordinal)); Assert.IsFalse(payload.Contains(root.Password, StringComparison.Ordinal));
    }
    [TestMethod]
    public async Task AuditFiltersNarrowNewestFirstResultsAndBindCursors()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var first = new AdminAuthFixture(); await root.InviteAsync(first, AdminSecurityPolicy.ViewerRole);
        using var second = new AdminAuthFixture(); await root.InviteAsync(second, AdminSecurityPolicy.ViewerRole);
        using var target = await root.Client.GetAsync("/admin/v1/audit-events?event=administrator_invited&targetType=administrator&targetId=" + first.UserId); Assert.AreEqual(HttpStatusCode.OK, target.StatusCode);
        var items = (await target.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray().ToArray();
        Assert.AreEqual(1, items.Length); Assert.AreEqual(root.UserId, items[0].GetProperty("actorId").GetString()); Assert.AreEqual("success", items[0].GetProperty("outcome").GetString());
        using var page = await root.Client.GetAsync("/admin/v1/audit-events?pageSize=1&event=administrator_invited&actorId=" + root.UserId); Assert.AreEqual(HttpStatusCode.OK, page.StatusCode);
        var body = await page.Content.ReadFromJsonAsync<JsonElement>(); string cursor = body.GetProperty("nextCursor").GetString()!;
        Assert.AreEqual(second.UserId, body.GetProperty("items")[0].GetProperty("targetId").GetString());
        using var next = await root.Client.GetAsync("/admin/v1/audit-events?pageSize=1&event=administrator_invited&actorId=" + root.UserId + "&cursor=" + Uri.EscapeDataString(cursor)); Assert.AreEqual(HttpStatusCode.OK, next.StatusCode);
        Assert.AreEqual(first.UserId, (await next.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items")[0].GetProperty("targetId").GetString());
        string future = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddDays(1).ToString("O"));
        using var empty = await root.Client.GetAsync("/admin/v1/audit-events?from=" + future); Assert.AreEqual(HttpStatusCode.OK, empty.StatusCode);
        Assert.AreEqual(0, (await empty.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").GetArrayLength());
        foreach (string query in new[] { "event=administrator_invited&cursor=" + Uri.EscapeDataString(cursor), "event=Not-A-Code", "targetType=" + new string('a', 33), "actorId=bad%20id", "from=" + future + "&to=" + future })
        { using var invalid = await root.Client.GetAsync("/admin/v1/audit-events?" + query); Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode, query); }
    }
    [TestMethod]
    public async Task LockoutAndDatabaseIdleExpiryRejectOtherwiseValidCredentials()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var user = new AdminAuthFixture(); await root.InviteAsync(user, AdminSecurityPolicy.ViewerRole); await user.AcceptAsync();
        for (int attempt = 0; attempt < 5; attempt++) { using var bad = await user.TryLoginAsync("Incorrect!9-longpassword"); Assert.AreEqual(HttpStatusCode.Unauthorized, bad.StatusCode); }
        using var locked = await user.TryLoginAsync(); Assert.AreEqual(HttpStatusCode.Unauthorized, locked.StatusCode);
        await using var store = new IdentityStoreFixture<AdminUser, AdminIdentityDbContext>("ADMIN_RUNTIME");
        var database = store.Services.GetRequiredService<AdminIdentityDbContext>();
        await database.Users.Where(row => row.Id == user.UserId).ExecuteUpdateAsync(set => set.SetProperty(row => row.LockoutEnd, (DateTimeOffset?)null).SetProperty(row => row.AccessFailedCount, 0));
        await user.LoginAsync();
        await database.Sessions.Where(row => row.UserId == user.UserId).ExecuteUpdateAsync(set => set.SetProperty(row => row.LastSeenAt, DateTimeOffset.UtcNow.AddMinutes(-16)));
        using var expired = await user.Client.GetAsync("/admin-auth/v1/me"); Assert.AreEqual(HttpStatusCode.Unauthorized, expired.StatusCode);
    }
}
