using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Huzstudio.Platform.Hosting;

public sealed class ManagementAssertion
{
    private readonly string audience;
    private const string Issuer = "huzstudio-admin-management";
    private const string Audience = "huzstudio-public-management";
    private readonly SymmetricSecurityKey key;
    private readonly JsonWebTokenHandler handler = new() { MapInboundClaims = false, MaximumTokenSizeInBytes = 4096 };
    public ManagementAssertion(string secret, string audience = Audience)
    {
        if (audience is not (Audience or "huzstudio-platform-management")) { throw new ArgumentException("Unknown management audience.", nameof(audience)); }
        this.audience = audience;
        byte[] bytes;
        try { bytes = Convert.FromBase64String(secret); }
        catch (FormatException) { throw new InvalidOperationException("Management signing key must be explicit base64-encoded random bytes."); }
        if (bytes.Length < 32) { throw new InvalidOperationException("Management signing key requires at least 32 random bytes."); }
        key = new(bytes);
    }
    public string Issue(string actor, string scope = "public-users.read", string method = "GET", string target = "/internal/admin/v1/users", string bodyHash = "")
    {
        if (!Guid.TryParse(actor, out _)) { throw new ArgumentException("A valid actor is required.", nameof(actor)); }
        DateTime now = DateTime.UtcNow;
        return handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            TokenType = "management+jwt",
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddSeconds(30),
            Subject = new ClaimsIdentity([new Claim("sub", actor), new Claim("scope", scope), new Claim("method", method), new Claim("target", target), new Claim("body", bodyHash), new Claim("jti", Guid.NewGuid().ToString("N"))]),
            SigningCredentials = new(key, SecurityAlgorithms.HmacSha256)
        });
    }
    public async Task<string?> ValidateAsync(string value, string scope = "public-users.read", string method = "GET", string target = "/internal/admin/v1/users", string bodyHash = "")
    {
        if (value.Length > 4096) { return null; }
        var result = await handler.ValidateTokenAsync(value, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = Issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = key,
            RequireSignedTokens = true,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.FromSeconds(5),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidTypes = ["management+jwt"]
        });
        if (!result.IsValid || result.SecurityToken is not JsonWebToken jwt || jwt.ValidTo - jwt.IssuedAt > TimeSpan.FromSeconds(30)
            || !jwt.TryGetClaim("scope", out var scopeClaim) || scopeClaim.Value != scope || !jwt.TryGetClaim("method", out var methodClaim) || methodClaim.Value != method
            || !jwt.TryGetClaim("target", out var targetClaim) || targetClaim.Value != target
            || !jwt.TryGetClaim("body", out var bodyClaim) || bodyClaim.Value != bodyHash || !jwt.TryGetClaim("sub", out var actor) || !Guid.TryParse(actor.Value, out _)) { return null; }
        return actor.Value;
    }
}
