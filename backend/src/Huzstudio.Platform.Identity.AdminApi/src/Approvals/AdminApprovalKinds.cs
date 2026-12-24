namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Only actions the admin host can execute itself after approval; financial commands keep their own quote flow.</summary>
internal static class AdminApprovalKinds
{
    internal const string PublicUserDeletion = "public_user_deletion";
    internal const string AdministratorMfaReset = "administrator_mfa_reset";
    internal static readonly TimeSpan Lifetime = TimeSpan.FromHours(72);
    internal static string? Permission(string? kind) => kind switch
    {
        PublicUserDeletion => AdminPermissions.PublicUsersDelete,
        AdministratorMfaReset => AdminPermissions.AdministratorsManage,
        _ => null
    };
    internal static string TargetType(string kind) => kind == PublicUserDeletion ? "public_user" : "administrator";
    internal static string Summary(string kind, string target) => kind == PublicUserDeletion
        ? "Genel kullanıcı hesabının 14 gün sonra kalıcı silinmesi planlanacak: " + target
        : "Yöneticinin iki adımlı doğrulaması sıfırlanacak: " + target;
}
