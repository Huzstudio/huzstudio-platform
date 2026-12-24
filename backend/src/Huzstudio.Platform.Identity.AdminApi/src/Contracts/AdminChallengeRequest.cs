namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminChallengeRequest(string? UserId, string? Token, string? Password)
{
    public override string ToString() => nameof(AdminChallengeRequest);
}
