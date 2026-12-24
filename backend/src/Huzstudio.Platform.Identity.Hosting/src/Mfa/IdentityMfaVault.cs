using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using OtpNet;

namespace Huzstudio.Platform.Identity.Hosting;

/// <summary>Technical factor storage; caller must hold its realm's user transaction lock.</summary>
public sealed class IdentityMfaVault<TUser>(UserManager<TUser> users, IDataProtectionProvider protection, TimeProvider clock) where TUser : IdentityUser
{
    private const string Provider = "Huzstudio.Mfa.v1";
    private const string Name = "ProtectedFactor";
    private IDataProtector Protector(TUser user) => protection.CreateProtector(Provider, typeof(TUser).FullName!, user.Id);
    private async Task<MfaStoredState?> LoadAsync(TUser user)
    {
        string? value = await users.GetAuthenticationTokenAsync(user, Provider, Name);
        return value is null ? null : JsonSerializer.Deserialize<MfaStoredState>(Protector(user).Unprotect(value));
    }
    private async Task StoreAsync(TUser user, MfaStoredState state)
    {
        if (!(await users.SetAuthenticationTokenAsync(user, Provider, Name, Protector(user).Protect(JsonSerializer.Serialize(state)))).Succeeded) { throw new InvalidOperationException("MFA storage failed."); }
    }
    public async Task<MfaStatusResponse> StatusAsync(TUser user)
    {
        var state = await LoadAsync(user); return new(user.TwoFactorEnabled, user.TwoFactorEnabled ? state?.RecoveryHashes.Length ?? 0 : 0);
    }
    public async Task<MfaSetupResponse?> SetupAsync(TUser user, string issuer)
    {
        if (user.TwoFactorEnabled) { return null; }
        string secret = Base32Encoding.ToString(RandomNumberGenerator.GetBytes(20)); var expires = clock.GetUtcNow().AddMinutes(10);
        await StoreAsync(user, new(secret, expires, -1, []));
        return new(secret, "otpauth://totp/" + Uri.EscapeDataString(issuer + ":" + user.Email) + "?secret=" + secret + "&issuer=" + Uri.EscapeDataString(issuer) + "&algorithm=SHA1&digits=6&period=30", expires);
    }
    public async Task<bool> VerifyAsync(TUser user, string? code, string? recovery, bool setup = false)
    {
        var state = await LoadAsync(user); if (state is null || setup && (user.TwoFactorEnabled || state.SetupExpiresAt <= clock.GetUtcNow()) || !setup && (!user.TwoFactorEnabled || state.SetupExpiresAt is not null)) { return false; }
        if (code is not null && recovery is not null) { return false; }
        if (code is { Length: 6 } && code.All(char.IsAsciiDigit))
        {
            if (!new Totp(Base32Encoding.ToBytes(state.Secret)).VerifyTotp(clock.GetUtcNow().UtcDateTime, code, out long step, new VerificationWindow(1, 1)) || step <= state.LastStep) { return false; }
            await StoreAsync(user, state with { LastStep = step, SetupExpiresAt = setup ? null : state.SetupExpiresAt }); return true;
        }
        if (!setup && recovery is { Length: 32 } && recovery.All(char.IsAsciiHexDigit))
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(recovery.ToUpperInvariant()));
            string? found = state.RecoveryHashes.FirstOrDefault(value => CryptographicOperations.FixedTimeEquals(hash, Convert.FromHexString(value)));
            if (found is null) { return false; }
            await StoreAsync(user, state with { RecoveryHashes = state.RecoveryHashes.Where(value => value != found).ToArray() }); return true;
        }
        return false;
    }
    public async Task<MfaRecoveryResponse> GenerateCodesAsync(TUser user)
    {
        var state = await LoadAsync(user) ?? throw new InvalidOperationException("MFA is not configured.");
        string[] codes = Enumerable.Range(0, 10).Select(_ => Convert.ToHexString(RandomNumberGenerator.GetBytes(16))).ToArray();
        await StoreAsync(user, state with { RecoveryHashes = codes.Select(code => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)))).ToArray() });
        return new(codes);
    }
    public async Task RemoveAsync(TUser user)
    {
        if (!(await users.RemoveAuthenticationTokenAsync(user, Provider, Name)).Succeeded || !(await users.SetTwoFactorEnabledAsync(user, false)).Succeeded) { throw new InvalidOperationException("MFA removal failed."); }
    }
}
