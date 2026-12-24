using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;

namespace Huzstudio.Platform.Media;

public sealed record R2StorageOptions(string AccountId, string Bucket, string AccessKeyId, string SecretAccessKey)
{
    public override string ToString() => nameof(R2StorageOptions);
    public static R2StorageOptions Create(IConfiguration configuration)
    {
        string? account = configuration["R2:AccountId"], bucket = configuration["R2:Bucket"], access = configuration["R2:AccessKeyId"], secret = configuration["R2:SecretAccessKey"];
        if (account is null || !Regex.IsMatch(account, "^[a-f0-9]{32}$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50))
            || bucket is null || !Regex.IsMatch(bucket, "^[a-z0-9][a-z0-9-]{1,61}[a-z0-9]$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50))
            || string.IsNullOrWhiteSpace(access) || string.IsNullOrWhiteSpace(secret) || access.Length > 256 || secret.Length > 256
            || access.Any(char.IsWhiteSpace) || secret.Any(char.IsWhiteSpace))
        { throw new InvalidOperationException("Explicit R2 account, bucket and scoped S3 credentials are required."); }
        return new(account, bucket, access, secret);
    }
}
