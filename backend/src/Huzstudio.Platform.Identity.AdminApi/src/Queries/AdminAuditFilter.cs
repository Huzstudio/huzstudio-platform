using System.Security.Cryptography;
using System.Text;

namespace Huzstudio.Platform.Identity.AdminApi;

public sealed record AdminAuditFilter(string? ActorId, string? TargetType, string? TargetId, string? Event, string? Outcome, DateTimeOffset? From, DateTimeOffset? To, bool Newest)
{
    internal static AdminAuditFilter? Parse(IQueryCollection query)
    {
        if (query.Keys.Any(key => key is not ("pageSize" or "cursor" or "actorId" or "targetType" or "targetId" or "event" or "outcome" or "from" or "to" or "order")) || query.Any(pair => pair.Value.Count != 1)) { return null; }
        static string? Text(IQueryCollection query, string key, int max) { string value = query[key].ToString().Trim(); return value.Length == 0 ? null : value.Length > max || value.Any(char.IsControl) ? "\0" : value; }
        string? actor = Text(query, "actorId", 128), type = Text(query, "targetType", 32), target = Text(query, "targetId", 128), name = Text(query, "event", 64), outcome = Text(query, "outcome", 16), order = Text(query, "order", 8);
        if (new[] { actor, type, target, name, outcome, order }.Contains("\0") || order is not (null or "asc" or "desc")) { return null; }
        if (actor is not null && !System.Text.RegularExpressions.Regex.IsMatch(actor, "^[A-Za-z0-9_.:-]{1,128}$")
            || target is not null && !System.Text.RegularExpressions.Regex.IsMatch(target, "^[A-Za-z0-9_.:-]{1,128}$")
            || new[] { type, name, outcome }.Any(value => value is not null && !System.Text.RegularExpressions.Regex.IsMatch(value, "^[a-z0-9_]+$"))) { return null; }
        DateTimeOffset? from = null, to = null;
        if (query.ContainsKey("from")) { if (!DateTimeOffset.TryParse(query["from"], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var parsed)) { return null; } from = parsed.ToUniversalTime(); }
        if (query.ContainsKey("to")) { if (!DateTimeOffset.TryParse(query["to"], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var parsed)) { return null; } to = parsed.ToUniversalTime(); }
        if (from is not null && to is not null && from >= to) { return null; }
        return new(actor, type, target, name, outcome, from, to, order != "asc");
    }
    /// <summary>Cursor kind binds the page chain to exactly one filter so a cursor cannot be replayed across filters.</summary>
    internal string CursorKind => "audit:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\u001f', ActorId, TargetType, TargetId, Event, Outcome, From?.ToString("O"), To?.ToString("O"), Newest))))[..16];
    internal IQueryable<AdminAuditEntry> Apply(IQueryable<AdminAuditEntry> query)
    {
        if (ActorId is not null) { query = query.Where(row => row.ActorId == ActorId); }
        if (TargetType is not null) { query = query.Where(row => row.TargetType == TargetType); }
        if (TargetId is not null) { query = query.Where(row => row.TargetId == TargetId); }
        if (Event is not null) { query = query.Where(row => row.Event == Event); }
        if (Outcome is not null) { query = query.Where(row => row.Outcome == Outcome); }
        if (From is not null) { query = query.Where(row => row.OccurredAt >= From); }
        if (To is not null) { query = query.Where(row => row.OccurredAt < To); }
        return query;
    }
}
