namespace Huzstudio.Platform.Identity.PublicApi;

public sealed record AccountLifecycleStatus(bool Frozen, DateTimeOffset? DeletionRequestedAt, DateTimeOffset? DeletionScheduledAt);
