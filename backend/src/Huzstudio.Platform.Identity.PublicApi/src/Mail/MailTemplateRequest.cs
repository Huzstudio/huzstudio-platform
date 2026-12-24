namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record MailTemplateRequest(string? Name, string? Subject, string? Body, string? Category)
{
    internal bool Valid => Name is { Length: >= 2 and <= 80 } && !Name.Any(char.IsControl) && Subject is { Length: >= 1 and <= 200 } && !Subject.Any(char.IsControl)
        && !string.IsNullOrWhiteSpace(Body) && Body.Length <= 8000 && Category is "operational" or "marketing";
    public override string ToString() => nameof(MailTemplateRequest);
}
