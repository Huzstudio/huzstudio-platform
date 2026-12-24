namespace Huzstudio.Platform.Identity.Hosting;

public sealed record IdentityEmail(string Recipient, string Subject, string Text, string? Html = null)
{
    public override string ToString() => nameof(IdentityEmail);
}
