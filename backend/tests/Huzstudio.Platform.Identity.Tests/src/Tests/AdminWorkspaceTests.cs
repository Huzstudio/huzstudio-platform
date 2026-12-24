using Huzstudio.Platform.Identity.AdminApi;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class AdminWorkspaceTests
{
    private static QueryCollection Query(params (string Key, string Value)[] values) => new(values.ToDictionary(pair => pair.Key, pair => new StringValues(pair.Value)));

    [TestMethod]
    public void AuditFilterAcceptsOnlyKnownBoundedFieldsAndBindsCursorToFilter()
    {
        var filter = AdminAuditFilter.Parse(Query(("event", "login_failed"), ("outcome", "denied"), ("from", "2026-10-01T00:00:00Z"), ("to", "2026-10-26T00:00:00Z"), ("order", "desc")));
        Assert.IsNotNull(filter);
        Assert.IsTrue(filter.Newest);
        Assert.AreEqual("login_failed", filter.Event);
        Assert.AreNotEqual(filter.CursorKind, AdminAuditFilter.Parse(Query(("event", "login_succeeded"), ("order", "desc")))!.CursorKind);
        Assert.IsNull(AdminAuditFilter.Parse(Query(("unknown", "x"))));
        Assert.IsNull(AdminAuditFilter.Parse(Query(("from", "2026-10-26T00:00:00Z"), ("to", "2026-10-01T00:00:00Z"))));
        Assert.IsNull(AdminAuditFilter.Parse(Query(("event", new string('a', 65)))));
        Assert.IsNull(AdminAuditFilter.Parse(Query(("order", "random"))));
    }

    [TestMethod]
    public void ApprovalKindsMapToExplicitPermissionsOnly()
    {
        Assert.AreEqual(AdminPermissions.PublicUsersDelete, AdminApprovalKinds.Permission(AdminApprovalKinds.PublicUserDeletion));
        Assert.AreEqual(AdminPermissions.AdministratorsManage, AdminApprovalKinds.Permission(AdminApprovalKinds.AdministratorMfaReset));
        Assert.IsNull(AdminApprovalKinds.Permission("dine_refund"));
        Assert.IsNull(AdminApprovalKinds.Permission(null));
        Assert.IsTrue(AdminPermissions.All.Contains(AdminPermissions.ApprovalsDecide));
        Assert.IsFalse(AdminPermissions.ReadOnly.Contains(AdminPermissions.ApprovalsDecide));
        Assert.IsFalse(AdminPermissions.AccessManagement.Contains(AdminPermissions.PublicUsersDelete));
    }

    [TestMethod]
    public void TicketSlaFollowsPriorityAndDunningSettingsAreBounded()
    {
        Assert.AreEqual(TimeSpan.FromHours(4), AdminTicketEndpoints.Sla("urgent"));
        Assert.AreEqual(TimeSpan.FromHours(72), AdminTicketEndpoints.Sla("normal"));
        Assert.AreEqual(TimeSpan.FromDays(7), AdminTicketEndpoints.Sla("low"));
        Assert.IsTrue(AdminDunningSettings.Default.Valid);
        Assert.IsFalse(new AdminDunningSettings(true, null, 7, 10).Valid);
        Assert.IsFalse(new AdminDunningSettings(false, null, 1, 10).Valid);
        Assert.IsFalse(new AdminDunningSettings(false, null, 7, 23).Valid);
        Assert.IsTrue(new AdminDunningSettings(true, Guid.NewGuid(), 7, 10).Valid);
    }

    [TestMethod]
    public void MailTemplatesRenderOnlyKnownPlainPlaceholders()
    {
        string text = MailTemplateRenderer.Render("Merhaba {{ad}} {{soyad}} <{{eposta}}> {{unknown}}", "Ada", "Yılmaz", "ada@example.invalid");
        Assert.AreEqual("Merhaba Ada Yılmaz <ada@example.invalid> {{unknown}}", text);
        Assert.AreEqual("Merhaba Merhaba", MailTemplateRenderer.Render("Merhaba {{ad}}", "", "", "x@example.invalid"));
        Assert.IsTrue(new MailTemplateRequest("Ödeme hatırlatma", "Konu", "Gövde", "operational").Valid);
        Assert.IsFalse(new MailTemplateRequest("Ödeme hatırlatma", "Konu", "Gövde", "promo").Valid);
        Assert.IsFalse(new MailTemplateRequest("x", "Konu", "Gövde", "operational").Valid);
    }
}
