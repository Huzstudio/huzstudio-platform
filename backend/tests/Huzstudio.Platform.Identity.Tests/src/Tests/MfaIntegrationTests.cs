using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using Huzstudio.Platform.Identity.AdminApi;
using Huzstudio.Platform.Identity.PublicApi;
using Huzstudio.Platform.Identity.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using OtpNet;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class MfaIntegrationTests
{
    [TestMethod]
    public async Task AdminMfaRequiresSecondFactorRejectsReplayAndRotatesRecoveryCodes()
    {
        using var root = new AdminAuthFixture(true); await root.LoginAsync();
        using var user = new AdminAuthFixture(); await root.InviteAsync(user, "00000000-0000-0000-0000-000000000002"); await user.AcceptAsync(); await user.LoginAsync();
        using var setup = await user.Client.PostAsJsonAsync("/admin-auth/v1/mfa/setup", new MfaProofRequest(user.Password)); Assert.AreEqual(HttpStatusCode.OK, setup.StatusCode);
        var factor = await setup.Content.ReadFromJsonAsync<MfaSetupResponse>(); Assert.IsNotNull(factor);
        string code = new Totp(Base32Encoding.ToBytes(factor.SharedKey)).ComputeTotp();
        using var enabled = await user.Client.PostAsJsonAsync("/admin-auth/v1/mfa/enable", new MfaProofRequest(user.Password, code)); Assert.AreEqual(HttpStatusCode.OK, enabled.StatusCode);
        var codes = await enabled.Content.ReadFromJsonAsync<MfaRecoveryResponse>(); Assert.HasCount(10, codes!.RecoveryCodes);
        await using (var store = new IdentityStoreFixture<AdminUser, AdminIdentityDbContext>("ADMIN_RUNTIME"))
        {
            var database = store.Services.GetRequiredService<AdminIdentityDbContext>();
            string serialized = string.Join(";", await database.UserTokens.Where(row => row.UserId == user.UserId).Select(row => row.Value).ToArrayAsync());
            Assert.IsFalse(serialized.Contains(factor.SharedKey, StringComparison.Ordinal));
            foreach (string recovery in codes.RecoveryCodes) { Assert.IsFalse(serialized.Contains(recovery, StringComparison.Ordinal)); }
        }
        using var revoked = await user.Client.GetAsync("/admin-auth/v1/me"); Assert.AreEqual(HttpStatusCode.Unauthorized, revoked.StatusCode);
        using var missing = await user.TryLoginAsync(); Assert.AreEqual(HttpStatusCode.Unauthorized, missing.StatusCode);
        using var replay = await user.Client.PostAsJsonAsync("/admin-auth/v1/sessions", new AdminLoginRequest(user.Email, user.Password, code)); Assert.AreEqual(HttpStatusCode.Unauthorized, replay.StatusCode);
        using var recovered = await user.Client.PostAsJsonAsync("/admin-auth/v1/sessions", new AdminLoginRequest(user.Email, user.Password, RecoveryCode: codes.RecoveryCodes[0])); Assert.AreEqual(HttpStatusCode.NoContent, recovered.StatusCode);
        await user.CsrfAsync();
        using var reused = await user.Client.PostAsJsonAsync("/admin-auth/v1/sessions", new AdminLoginRequest(user.Email, user.Password, RecoveryCode: codes.RecoveryCodes[0])); Assert.AreEqual(HttpStatusCode.Unauthorized, reused.StatusCode);
        using var rotate = await user.Client.PostAsJsonAsync("/admin-auth/v1/mfa/recovery-codes", new MfaProofRequest(user.Password, RecoveryCode: codes.RecoveryCodes[1])); Assert.AreEqual(HttpStatusCode.OK, rotate.StatusCode);
        var fresh = await rotate.Content.ReadFromJsonAsync<MfaRecoveryResponse>();
        await user.CsrfAsync(); using var old = await user.Client.PostAsJsonAsync("/admin-auth/v1/sessions", new AdminLoginRequest(user.Email, user.Password, RecoveryCode: codes.RecoveryCodes[2])); Assert.AreEqual(HttpStatusCode.Unauthorized, old.StatusCode);
        using var newLogin = await user.Client.PostAsJsonAsync("/admin-auth/v1/sessions", new AdminLoginRequest(user.Email, user.Password, RecoveryCode: fresh!.RecoveryCodes[0])); Assert.AreEqual(HttpStatusCode.NoContent, newLogin.StatusCode);
        await user.CsrfAsync(); using var disable = await user.Client.PostAsJsonAsync("/admin-auth/v1/mfa/disable", new MfaProofRequest(user.Password, RecoveryCode: fresh.RecoveryCodes[1])); Assert.AreEqual(HttpStatusCode.NoContent, disable.StatusCode);
        await user.LoginAsync();
    }
    [TestMethod]
    public async Task PublicMfaPersistsAcrossPasswordRecoveryAndSeparatesRealmSecrets()
    {
        using var user = new PublicAuthFixture(); await user.RegisterAsync(); await user.LoginAsync();
        using var noPassword = await user.Client.PostAsJsonAsync("/auth/v1/mfa/setup", new MfaProofRequest("Wrong-long-password")); Assert.AreEqual(HttpStatusCode.BadRequest, noPassword.StatusCode);
        using var setup = await user.Client.PostAsJsonAsync("/auth/v1/mfa/setup", new MfaProofRequest(user.Password)); Assert.AreEqual(HttpStatusCode.OK, setup.StatusCode);
        var factor = await setup.Content.ReadFromJsonAsync<MfaSetupResponse>(); string code = new Totp(Base32Encoding.ToBytes(factor!.SharedKey)).ComputeTotp();
        using var enable = await user.Client.PostAsJsonAsync("/auth/v1/mfa/enable", new MfaProofRequest(user.Password, code)); Assert.AreEqual(HttpStatusCode.OK, enable.StatusCode);
        var codes = await enable.Content.ReadFromJsonAsync<MfaRecoveryResponse>();
        await user.CsrfAsync(); using var noMfa = await user.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(user.Registration.Email, user.Password)); Assert.AreEqual(HttpStatusCode.Conflict, noMfa.StatusCode);
        StringAssert.Contains(await noMfa.Content.ReadAsStringAsync(), "two_factor_required");
        Assert.IsFalse(noMfa.Headers.Contains("Set-Cookie"));
        using var anonymous = await user.Client.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using var wrongPassword = await user.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(user.Registration.Email, "Wrong-long-password!")); Assert.AreEqual(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        using var login = await user.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(user.Registration.Email, user.Password, RecoveryCode: codes!.RecoveryCodes[0])); Assert.AreEqual(HttpStatusCode.NoContent, login.StatusCode);
        await user.CsrfAsync(); using var status = await user.Client.GetAsync("/auth/v1/mfa/"); var state = await status.Content.ReadFromJsonAsync<MfaStatusResponse>(); Assert.IsTrue(state!.Enabled); Assert.AreEqual(9, state.RecoveryCodesLeft);
        using var reset = await user.Client.PostAsJsonAsync("/auth/v1/password-resets", new { email = user.Registration.Email }); Assert.AreEqual(HttpStatusCode.Accepted, reset.StatusCode);
        var resetMessage = await user.MessageAsync("password-reset"); string password = "Changed!9-" + Guid.NewGuid().ToString("N");
        using var complete = await user.Client.PostAsJsonAsync("/auth/v1/password-resets/complete", new CompletePasswordResetRequest(resetMessage.UserId, resetMessage.Token, password)); Assert.AreEqual(HttpStatusCode.NoContent, complete.StatusCode);
        await user.CsrfAsync(); using var stillMfa = await user.Client.PostAsJsonAsync("/auth/v1/sessions", new LoginRequest(user.Registration.Email, password)); Assert.AreEqual(HttpStatusCode.Conflict, stillMfa.StatusCode);
    }
}
