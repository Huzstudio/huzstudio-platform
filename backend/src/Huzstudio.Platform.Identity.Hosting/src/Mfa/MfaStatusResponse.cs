namespace Huzstudio.Platform.Identity.Hosting;

public sealed record MfaStatusResponse(bool Enabled, int RecoveryCodesLeft);
