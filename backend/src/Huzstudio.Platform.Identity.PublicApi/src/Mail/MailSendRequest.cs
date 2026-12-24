namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record MailSendRequest(Guid RequestId, string? Subject, string? Body, string Audience, string[] UserIds, DateTimeOffset? ScheduledAt, Guid? TemplateId = null, string? Category = null)
{
    public override string ToString() => nameof(MailSendRequest);
}
