namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminDunningSettings(bool Enabled, Guid? TemplateId, int IntervalDays, int SendHour)
{
    internal const string Key = "billing.dunning";
    internal static readonly AdminDunningSettings Default = new(false, null, 7, 10);
    internal bool Valid => IntervalDays is >= 3 and <= 30 && SendHour is >= 8 and <= 20 && (!Enabled || TemplateId is not null);
    public override string ToString() => nameof(AdminDunningSettings);
}
