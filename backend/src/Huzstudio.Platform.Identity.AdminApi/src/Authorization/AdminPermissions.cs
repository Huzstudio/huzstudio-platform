namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminPermissions
{
    internal const string StudioManage = "platform.studio.manage";
    internal const string SiteVisitsRead = "platform.site-visits.read";
    internal const string DineBillingRead = "products.dine.billing.read";
    internal const string DineBillingManage = "products.dine.billing.manage";
    internal const string DineBillingCatalogManage = "products.dine.billing.catalog.manage";
    internal const string DineBillingRefund = "products.dine.billing.refund";
    internal const string DineVisitsRead = "products.dine.visits.read";
    internal const string DineSupportRead = "products.dine.support.read";
    internal const string DineContentManage = "products.dine.content.manage";
    internal const string DinePublish = "products.dine.publication.manage";
    internal const string DineDomainsManage = "products.dine.domains.manage";
    internal const string DineMediaManage = "products.dine.media.manage";
    internal const string DineBackupsManage = "products.dine.backups.manage";
    internal const string DineRead = "products.dine.read";
    internal const string OverviewRead = "administration.overview.read";
    internal const string AdministratorsRead = "administration.administrators.read";
    internal const string AdministratorsManage = "administration.administrators.manage";
    internal const string RolesRead = "administration.roles.read";
    internal const string RolesManage = "administration.roles.manage";
    internal const string AuditRead = "administration.audit.read";
    internal const string PublicUsersRead = "platform.users.read";
    internal const string PublicUsersProfileRead = "platform.users.profile.read";
    internal const string PublicUsersManage = "platform.users.manage";
    internal const string PublicUsersSecurityRead = "platform.users.security.read";
    internal const string PublicUsersMediaRead = "platform.users.media.read";
    internal const string PublicUsersMediaManage = "platform.users.media.manage";
    internal const string LocationsRead = "platform.locations.read";
    internal const string LocationsManage = "platform.locations.manage";
    internal const string OrganizationsRead = "platform.organizations.read";
    internal const string OrganizationsManage = "platform.organizations.manage";
    internal const string ProductsRead = "platform.products.read";
    internal const string ProductsManage = "platform.products.manage";
    internal const string OperationsRead = "platform.operations.read";
    internal const string MailRead = "platform.mail.read";
    internal const string MailSend = "platform.mail.send";
    internal const string MailManage = "platform.mail.manage";
    internal const string ApprovalsDecide = "administration.approvals.decide";
    internal const string SessionsManage = "administration.sessions.manage";
    internal const string SecurityRead = "administration.security.read";
    internal const string AuditExport = "administration.audit.export";
    internal const string PublicUsersDelete = "platform.users.delete";
    internal const string TicketsRead = "support.tickets.read";
    internal const string TicketsManage = "support.tickets.manage";
    internal const string DeploymentsRead = "platform.deployments.read";
    internal const string AnnouncementsRead = "platform.announcements.read";
    internal const string AnnouncementsManage = "platform.announcements.manage";
    internal const string FlagsRead = "platform.flags.read";
    internal const string FlagsManage = "platform.flags.manage";
    internal const string MailTemplatesManage = "platform.mail.templates.manage";
    internal const string ClaimType = "huzstudio.admin.permission";
    internal static readonly AdminPermissionDefinition[] Catalog = [
        new(StudioManage, "Edit and publish localized public huzstudio website content."),
        new(SiteVisitsRead, "Read 30-day Auth, Account and Dine application visits including IP addresses."),
        new(ApprovalsDecide, "Approve or reject another administrator's dual-control request."),
        new(SessionsManage, "Read and revoke other administrators' active sessions."),
        new(SecurityRead, "Read aggregated sign-in failure and lockout signals."),
        new(AuditExport, "Export filtered administration audit events as CSV."),
        new(PublicUsersDelete, "Request or cancel scheduled public account erasure."),
        new(TicketsRead, "Read internal support tickets."),
        new(TicketsManage, "Create, assign, comment and close internal support tickets."),
        new(DeploymentsRead, "Read recorded service deployment history."),
        new(AnnouncementsRead, "Read product maintenance announcements."),
        new(AnnouncementsManage, "Publish and end product maintenance announcements."),
        new(FlagsRead, "Read platform feature flags."),
        new(FlagsManage, "Change platform feature flag targeting."),
        new(MailTemplatesManage, "Create and change operational mail templates."),
        new(DineSupportRead, "Dine remote support: support.read."),
        new(DineContentManage, "Dine remote support: content.manage."),
        new(DinePublish, "Dine remote support: publication.manage."),
        new(DineDomainsManage, "Dine remote support: domains.manage."),
        new(DineMediaManage, "Dine remote support: media.manage."),
        new(DineBackupsManage, "Dine remote support: backups.manage."),
        new(DineBillingRead, "Read Dine subscription, billing owner summaries, orders and payment configuration."),
        new(DineBillingManage, "Preview and execute audited Dine renewal, plan and reconciliation commands."),
        new(DineBillingCatalogManage, "Preview and execute audited Dine product pricing and discount catalog changes."),
        new(DineBillingRefund, "Preview and submit bounded, audited Dine order refunds."),
        new(DineVisitsRead, "Read 30-day anonymous menu visit details and lifetime menu totals."),
        new(DineRead, "Read Dine business summaries, publication metadata and diagnostic issues."),
        new(MailRead, "Read public email delivery metadata and operational status."),
        new(MailSend, "Send operational email to active verified public users."),
        new(MailManage, "Retry or cancel pending manual email."),
        new(PublicUsersSecurityRead, "Read public account security status without credentials."),
        new(PublicUsersMediaRead, "Read private public user profile photos."),
        new(PublicUsersMediaManage, "Remove public user profile photos."),
        new(LocationsRead, "Read global location catalog and source metadata."),
        new(LocationsManage, "Enable or disable location catalog entries."),
        new(OverviewRead, "Read administration overview and feature inventory."),
        new(AdministratorsRead, "Read administrator accounts."), new(AdministratorsManage, "Invite and manage permitted administrators."),
        new(RolesRead, "Read roles and permission definitions."), new(RolesManage, "Manage permitted custom roles."), new(AuditRead, "Read administration audit events."), new(PublicUsersRead, "Read public user directory."), new(PublicUsersProfileRead, "Read personal public user profile."), new(PublicUsersManage, "Manage public user profile, status and sessions."), new(OrganizationsRead, "Read organizations, members and product access."), new(OrganizationsManage, "Manage organizations, memberships and product access."), new(ProductsRead, "Read platform product catalog."), new(ProductsManage, "Manage platform product catalog."), new(OperationsRead, "Read bounded platform operational telemetry.")];
    internal static readonly HashSet<string> All = Catalog.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
    internal static readonly string[] AccessManagement = [OverviewRead, AdministratorsRead, AdministratorsManage, RolesRead, RolesManage, AuditRead, PublicUsersRead];
    internal static readonly string[] ReadOnly = [OverviewRead, AdministratorsRead, RolesRead, AuditRead, PublicUsersRead];
}
