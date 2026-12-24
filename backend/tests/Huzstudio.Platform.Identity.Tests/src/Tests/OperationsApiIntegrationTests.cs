using System.Net;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class OperationsApiIntegrationTests
{
    [TestMethod]
    public async Task OperationsQueriesRequireExplicitPermissionAndRejectArbitraryServices()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var invalid = await root.Client.GetAsync("/admin/v1/operations/logs?service=https://untrusted.invalid"); Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var query = await root.Client.GetAsync("/admin/v1/operations/arbitrary?service=huzstudio-platform-api"); Assert.AreEqual(HttpStatusCode.BadRequest, query.StatusCode);
        foreach (string path in new[] { "metrics?service=huzstudio-platform-api&window=365d", "metrics?service=huzstudio-platform-api&query=up", "logs?service=huzstudio-platform-api&level=fatal", "metrics?service=huzstudio-platform-api&service=huzstudio-identity-admin" })
        {
            using var rejected = await root.Client.GetAsync("/admin/v1/operations/" + path); Assert.AreEqual(HttpStatusCode.BadRequest, rejected.StatusCode);
        }
        using var health = await root.Client.GetAsync("/admin/v1/operations/health?service=huzstudio-platform-api"); Assert.AreEqual(HttpStatusCode.OK, health.StatusCode);
        using var viewer = new AdminAuthFixture(); await root.InviteAsync(viewer, "00000000-0000-0000-0000-000000000002"); await viewer.AcceptAsync(); await viewer.LoginAsync();
        foreach (string kind in new[] { "metrics", "health", "endpoints", "alerts", "alert-history" })
        {
            using var restricted = await viewer.Client.GetAsync("/admin/v1/operations/" + kind + "?service=huzstudio-platform-api"); Assert.AreEqual(HttpStatusCode.Forbidden, restricted.StatusCode);
        }
        using var denied = await viewer.Client.GetAsync("/admin/v1/operations/logs?service=huzstudio-platform-api"); Assert.AreEqual(HttpStatusCode.Forbidden, denied.StatusCode);
    }
}
