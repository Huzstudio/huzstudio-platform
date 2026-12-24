namespace Huzstudio.Platform.Identity.PublicApi;

internal static class MailJournal
{
    internal static void Enqueue(PublicIdentityDbContext database, ConfirmationOutbox message, string recipient)
    {
        database.MailMessages.Add(new()
        {
            Id = message.Id,
            UserId = message.UserId,
            Recipient = recipient,
            Subject = "Huzstudio — " + PublicAuthEmailCatalog.ForPurpose(message.Purpose).Subject,
            Purpose = message.Purpose,
            CreatedAt = message.CreatedAt,
            NextAttemptAt = message.CreatedAt,
            ExpiresAt = message.ExpiresAt
        });
    }
}
