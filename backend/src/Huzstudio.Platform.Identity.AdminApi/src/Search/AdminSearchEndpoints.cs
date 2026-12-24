using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>One query across every directory the caller may read; each section is omitted when its permission is missing.</summary>
internal static class AdminSearchEndpoints
{
    internal static void MapAdminSearch(this WebApplication app)
    {
        app.MapGet("/admin/v1/search", async (string? q, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient directory, AdminDineClient dine) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            string term = (q ?? "").Trim();
            if (term.Length is < 2 or > 100 || term.Any(char.IsControl)) { return Results.BadRequest(); }
            var token = context.RequestAborted; var permissions = actor.Permissions;
            string pattern = "%" + term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            var sections = new JsonObject();
            if (permissions.Contains(AdminPermissions.AdministratorsRead))
            {
                var rows = await database.Users.AsNoTracking().Where(user => EF.Functions.ILike(user.Email!, pattern) || EF.Functions.ILike(user.FirstName, pattern) || EF.Functions.ILike(user.LastName, pattern))
                    .OrderBy(user => user.Email).Take(5).Select(user => new { user.Id, user.Email, user.FirstName, user.LastName }).ToArrayAsync(token);
                sections["administrators"] = Items(rows.Select(row => Item(row.Id, Join(row.FirstName, row.LastName, row.Email), row.Email, "/administrators/" + row.Id)));
            }
            if (permissions.Contains(AdminPermissions.RolesRead))
            {
                var rows = await database.Roles.AsNoTracking().Where(role => EF.Functions.ILike(role.Name!, pattern)).OrderBy(role => role.Name).Take(5).Select(role => new { role.Id, role.Name }).ToArrayAsync(token);
                sections["roles"] = Items(rows.Select(row => Item(row.Id, row.Name ?? row.Id, null, "/roles/" + row.Id)));
            }
            if (permissions.Contains(AdminPermissions.TicketsRead))
            {
                var rows = await database.Tickets.AsNoTracking().Where(ticket => EF.Functions.ILike(ticket.Subject, pattern) || ticket.TargetId == term).OrderByDescending(ticket => ticket.UpdatedAt).Take(5)
                    .Select(ticket => new { ticket.Id, ticket.Subject, ticket.Status }).ToArrayAsync(token);
                sections["tickets"] = Items(rows.Select(row => Item(row.Id.ToString(), row.Subject, row.Status, "/tickets/" + row.Id)));
            }
            if (permissions.Contains(AdminPermissions.PublicUsersRead))
            {
                var reply = AdminServiceReply.From(await directory.ReadAsync(actor.User.Id, 5, term, null, token));
                sections["users"] = reply.Ok && reply.Json!["items"] is JsonArray users ? Items(users.Select(user => Item(user!["id"]!.GetValue<string>(),
                    Join(user["firstName"]?.GetValue<string>() ?? "", user["lastName"]?.GetValue<string>() ?? "", user["email"]?.GetValue<string>()), user["email"]?.GetValue<string>(),
                    permissions.Contains(AdminPermissions.PublicUsersProfileRead) ? "/users/" + user["id"]!.GetValue<string>() : null))) : Unavailable();
            }
            if (permissions.Contains(AdminPermissions.OrganizationsRead))
            {
                var reply = AdminServiceReply.From(await directory.SendAsync(actor.User.Id, "platform-organizations.read", HttpMethod.Get, "/internal/admin/v1/platform/organizations?pageSize=5&search=" + Uri.EscapeDataString(term), null, null, null, token));
                sections["organizations"] = reply.Ok && reply.Json!["items"] is JsonArray rows ? Items(rows.Select(row => Item(row!["id"]!.GetValue<string>(), row["name"]!.GetValue<string>(), null, "/organizations/" + row["id"]!.GetValue<string>()))) : Unavailable();
            }
            if (permissions.Contains(AdminPermissions.DineRead))
            {
                var reply = await dine.GetAsync(actor.User.Id, "/internal/admin/v1/dine/businesses?pageSize=5&search=" + Uri.EscapeDataString(term), token);
                sections["dineBusinesses"] = reply.Ok && reply.Json!["items"] is JsonArray rows ? Items(rows.Select(row => Item(row!["id"]!.GetValue<string>(), row["name"]!.GetValue<string>(),
                    row["customDomain"]?.GetValue<string>() ?? row["subdomain"]?.GetValue<string>(), "/dine/businesses/" + row["id"]!.GetValue<string>()))) : Unavailable();
            }
            // The search text can contain personal data; only the fact of a search is recorded.
            sessions.Audit(actor.User.Id, "search", null, "global_search"); await database.SaveChangesAsync(token);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(sections);
        }).RequireAuthorization();
    }
    private static string Join(string first, string last, string? fallback) => string.Join(' ', new[] { first, last }.Where(part => part.Length > 0)) is { Length: > 0 } name ? name : fallback ?? "—";
    private static JsonObject Item(string id, string title, string? detail, string? href) => new() { ["id"] = id, ["title"] = title, ["detail"] = detail, ["href"] = href };
    private static JsonObject Items(IEnumerable<JsonObject> rows) => new() { ["state"] = "available", ["items"] = new JsonArray(rows.ToArray<JsonNode>()) };
    private static JsonObject Unavailable() => new() { ["state"] = "unavailable", ["items"] = new JsonArray() };
}
