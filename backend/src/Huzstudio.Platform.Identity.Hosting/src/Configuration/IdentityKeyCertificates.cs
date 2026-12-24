using Microsoft.Extensions.Configuration;
using System.Security.Cryptography.X509Certificates;

namespace Huzstudio.Platform.Identity.Hosting;

public static class IdentityKeyCertificates
{
    public static X509Certificate2 Load(IConfiguration configuration, string prefix)
    {
        string? path = configuration[prefix + "Path"];
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path) || !File.Exists(path)
            || new FileInfo(path).LinkTarget is not null || OperatingSystem.IsWindows()
            || (File.GetUnixFileMode(path) & ~(UnixFileMode.UserRead | UnixFileMode.UserWrite)) != 0)
        { throw new InvalidOperationException("An explicit private identity key certificate file is required."); }
        var certificate = X509CertificateLoader.LoadPkcs12FromFile(path, configuration[prefix + "Password"], OperatingSystem.IsMacOS() ? X509KeyStorageFlags.DefaultKeySet : X509KeyStorageFlags.EphemeralKeySet);
        if (!certificate.HasPrivateKey || certificate.NotAfter.ToUniversalTime() <= DateTime.UtcNow || certificate.NotBefore.ToUniversalTime() > DateTime.UtcNow)
        { certificate.Dispose(); throw new InvalidOperationException("A valid identity private key certificate is required."); }
        return certificate;
    }
}
