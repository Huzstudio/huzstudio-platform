using Huzstudio.Platform.Identity.Hosting;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed record LocalConfirmationOptions(string KeyDirectory, string MailboxDirectory)
{
    internal static LocalConfirmationOptions Create(string? root)
    {
        var paths = IdentitySecretPaths.Create(root); return new(paths.KeyDirectory, paths.MailboxDirectory);
    }
}
