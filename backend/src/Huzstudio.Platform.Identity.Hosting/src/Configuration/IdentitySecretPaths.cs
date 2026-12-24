namespace Huzstudio.Platform.Identity.Hosting;

public sealed record IdentitySecretPaths(string KeyDirectory, string MailboxDirectory)
{
    public static IdentitySecretPaths Create(string? root)
    {
        if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root))
        {
            throw new InvalidOperationException("An explicit private local confirmation directory is required.");
        }
        if (OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Local confirmation delivery is verified on Linux and macOS only."); }
        string absolute = Path.GetFullPath(root);
        PrivateDirectory(absolute);
        string keys = Path.Combine(absolute, "keys");
        string mailbox = Path.Combine(absolute, "mailbox");
        PrivateDirectory(keys);
        PrivateDirectory(mailbox);
        return new(keys, mailbox);
    }

    private static void PrivateDirectory(string path)
    {
        if (OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException(); }
        Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        UnixFileMode publicBits = UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute |
            UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;
        if ((File.GetUnixFileMode(path) & publicBits) != 0 || new DirectoryInfo(path).LinkTarget is not null)
        {
            throw new InvalidOperationException("Local confirmation directories must be private and must not be symbolic links.");
        }
    }
}
