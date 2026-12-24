namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed record AuthEmailContent(string Subject, string Title, string Description, string ActionLabel, string Footer);
