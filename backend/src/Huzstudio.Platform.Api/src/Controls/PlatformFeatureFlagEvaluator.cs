using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Huzstudio.Platform.Api;

internal static class PlatformFeatureFlagEvaluator
{
    /// <summary>Deterministic per organization so a rollout percentage never flaps between requests.</summary>
    internal static bool Enabled(PlatformFeatureFlag flag, string product, Guid? organization)
    {
        if (!flag.Enabled) { return false; }
        var products = JsonSerializer.Deserialize<string[]>(flag.Products) ?? [];
        if (products.Length > 0 && !products.Contains(product, StringComparer.Ordinal)) { return false; }
        var organizations = JsonSerializer.Deserialize<string[]>(flag.Organizations) ?? [];
        if (organizations.Length > 0) { return organization is { } id && organizations.Contains(id.ToString(), StringComparer.Ordinal); }
        if (flag.Percentage >= 100) { return true; }
        if (flag.Percentage <= 0 || organization is null) { return false; }
        int bucket = (int)(BitConverter.ToUInt32(SHA256.HashData(Encoding.UTF8.GetBytes(flag.Key + ":" + organization.Value.ToString())), 0) % 100);
        return bucket < flag.Percentage;
    }
}
