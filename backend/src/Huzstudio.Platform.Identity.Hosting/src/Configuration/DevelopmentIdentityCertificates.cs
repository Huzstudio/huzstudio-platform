using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Huzstudio.Platform.Identity.Hosting;

public static class DevelopmentIdentityCertificates
{
    public static X509Certificate2 Load(string directory, string name)
    {
        string path = Path.Combine(directory, name + ".pfx");
        if (!File.Exists(path))
        {
            using var rsa = RSA.Create(3072);
            var request = new CertificateRequest("CN=Huzstudio local " + name, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddYears(2));
            string temporary = path + "." + Guid.NewGuid().ToString("N");
            try
            {
                if (OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException(); }
                using (var file = new FileStream(temporary, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite }))
                { file.Write(certificate.Export(X509ContentType.Pfx)); }
                try { File.Move(temporary, path, false); }
                catch (IOException) when (File.Exists(path)) { }
            }
            finally { if (File.Exists(temporary)) { File.Delete(temporary); } }
        }
        if (OperatingSystem.IsWindows() || new FileInfo(path).LinkTarget is not null || (File.GetUnixFileMode(path) & ~(UnixFileMode.UserRead | UnixFileMode.UserWrite)) != 0)
        { throw new InvalidOperationException("Local identity certificates must be private files."); }
        var result = X509CertificateLoader.LoadPkcs12FromFile(path, null, OperatingSystem.IsMacOS() ? X509KeyStorageFlags.DefaultKeySet : X509KeyStorageFlags.EphemeralKeySet);
        if (result.NotAfter.ToUniversalTime() <= DateTime.UtcNow) { result.Dispose(); throw new InvalidOperationException("Local identity certificate expired."); }
        return result;
    }
}
