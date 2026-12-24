using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Internal support tickets with SLA due dates, assignment, comments and bulk creation.</summary>
internal static class AdminTicketEndpoints
{
    private static readonly string[] Statuses = ["open", "pending", "resolved", "closed"];
    private static readonly string[] Priorities = ["low", "normal", "high", "urgent"];
    private static readonly string[] Targets = ["none", "public_user", "organization", "dine_business"];
    internal static TimeSpan Sla(string priority) => priority switch { "urgent" => TimeSpan.FromHours(4), "high" => TimeSpan.FromHours(24), "low" => TimeSpan.FromDays(7), _ => TimeSpan.FromHours(72) };
    internal static void MapAdminTickets(this WebApplication app)
    {
        var group = app.MapGroup("/admin/v1/tickets").RequireAuthorization().AddEndpointFilter<AdminCsrfFilter>();
        group.MapGet("/", async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, AdminCursorCodec cursors, TimeProvider clock) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            var q = context.Request.Query;
            if (q.Keys.Any(key => key is not ("status" or "assignee" or "targetType" or "targetId" or "search" or "overdue" or "cursor")) || q.Any(pair => pair.Value.Count != 1)) { return Results.BadRequest(); }
            string status = q["status"].ToString(), assignee = q["assignee"].ToString(), targetType = q["targetType"].ToString(), targetId = q["targetId"].ToString(), search = q["search"].ToString().Trim();
            if (status is not ("" or "active") && !Statuses.Contains(status) || assignee is not ("" or "me" or "none") || targetType.Length > 0 && !Targets.Contains(targetType) || targetId.Length > 128 || search.Length > 100 || search.Any(char.IsControl)) { return Results.BadRequest(); }
            string kind = "tickets:" + string.Join('|', status, assignee, targetType, targetId, search, q["overdue"].ToString());
            if (!cursors.TryDecode(q["cursor"].ToString() is { Length: > 0 } c ? c : null, kind, actor.User.Id, out var after)) { return Results.BadRequest(); }
            var now = clock.GetUtcNow(); string me = actor.User.Id;
            var query = database.Tickets.AsNoTracking();
            if (status == "active") { query = query.Where(row => row.Status == "open" || row.Status == "pending"); } else if (status.Length > 0) { query = query.Where(row => row.Status == status); }
            if (assignee == "me") { query = query.Where(row => row.AssigneeId == me); } else if (assignee == "none") { query = query.Where(row => row.AssigneeId == null); }
            if (targetType.Length > 0) { query = query.Where(row => row.TargetType == targetType); }
            if (targetId.Length > 0) { query = query.Where(row => row.TargetId == targetId); }
            if (search.Length > 0) { string pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%"; query = query.Where(row => EF.Functions.ILike(row.Subject, pattern)); }
            if (q["overdue"] == "true") { query = query.Where(row => row.DueAt < now && (row.Status == "open" || row.Status == "pending")); }
            if (after is not null) { var id = Guid.Parse(after.Id); query = query.Where(row => EF.Functions.LessThan(ValueTuple.Create(row.UpdatedAt, row.Id), ValueTuple.Create(after.Time, id))); }
            var rows = await query.OrderByDescending(row => row.UpdatedAt).ThenByDescending(row => row.Id).Take(26).ToArrayAsync(context.RequestAborted);
            var page = rows.Take(25).ToArray();
            var people = page.Select(row => row.AssigneeId).Where(id => id is not null).Distinct().ToArray();
            var names = await database.Users.AsNoTracking().Where(user => people.Contains(user.Id)).ToDictionaryAsync(user => user.Id, user => user.Email, context.RequestAborted);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new
            {
                items = page.Select(row => View(row, now, row.AssigneeId is null ? null : names.GetValueOrDefault(row.AssigneeId))),
                nextCursor = rows.Length > 25 ? cursors.Encode(kind, actor.User.Id, page[^1].UpdatedAt, page[^1].Id.ToString()) : null,
                summary = new
                {
                    open = await database.Tickets.CountAsync(row => row.Status == "open" || row.Status == "pending", context.RequestAborted),
                    overdue = await database.Tickets.CountAsync(row => row.DueAt < now && (row.Status == "open" || row.Status == "pending"), context.RequestAborted),
                    mine = await database.Tickets.CountAsync(row => row.AssigneeId == me && (row.Status == "open" || row.Status == "pending"), context.RequestAborted)
                }
            });
        }).RequireAuthorization(AdminPermissions.TicketsRead);
        group.MapGet("/{id:guid}", async (Guid id, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, TimeProvider clock) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            var row = await database.Tickets.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, context.RequestAborted); if (row is null) { return Results.NotFound(); }
            var comments = await database.TicketComments.AsNoTracking().Where(item => item.TicketId == id).OrderBy(item => item.CreatedAt).Take(200).ToArrayAsync(context.RequestAborted);
            var people = comments.Select(item => (string?)item.AuthorId).Append(row.AssigneeId).Append(row.CreatedBy).Where(item => item is not null).Distinct().ToArray();
            var names = await database.Users.AsNoTracking().Where(user => people.Contains(user.Id)).ToDictionaryAsync(user => user.Id, user => user.Email, context.RequestAborted);
            context.Response.Headers.ETag = "\"" + row.Version.ToString("N") + "\""; context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new
            {
                ticket = View(row, clock.GetUtcNow(), row.AssigneeId is null ? null : names.GetValueOrDefault(row.AssigneeId)),
                createdByEmail = names.GetValueOrDefault(row.CreatedBy),
                comments = comments.Select(item => new { item.Id, item.AuthorId, authorEmail = names.GetValueOrDefault(item.AuthorId), item.Body, item.CreatedAt })
            });
        }).RequireAuthorization(AdminPermissions.TicketsRead);
        group.MapPost("/", (AdminTicketRequest request, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, AdminNotifier notifier, TimeProvider clock) =>
            CreateAsync(request, false, context, sessions, database, notifier, clock)).RequireAuthorization(AdminPermissions.TicketsManage);
        group.MapPost("/bulk", (AdminTicketRequest request, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, AdminNotifier notifier, TimeProvider clock) =>
            CreateAsync(request, true, context, sessions, database, notifier, clock)).RequireAuthorization(AdminPermissions.TicketsManage);
        group.MapPut("/{id:guid}", async (Guid id, AdminTicketRequest request, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, AdminNotifier notifier, TimeProvider clock) =>
        {
            if (request.Status is null || !Statuses.Contains(request.Status) || request.Priority is null || !Priorities.Contains(request.Priority) || request.AssigneeId is { } a && !Guid.TryParse(a, out _)) { return AdminResults.Invalid("$"); }
            var token = context.RequestAborted;
            await using var transaction = await database.Database.BeginTransactionAsync(token);
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (!actor.Permissions.Contains(AdminPermissions.TicketsManage)) { return Results.Forbid(); }
            var row = await database.Tickets.SingleOrDefaultAsync(item => item.Id == id, token); if (row is null) { return Results.NotFound(); }
            if (context.Request.Headers.IfMatch.Count == 0) { return Results.StatusCode(428); }
            if (context.Request.Headers.IfMatch.ToString() != "\"" + row.Version.ToString("N") + "\"") { return Results.StatusCode(412); }
            if (request.AssigneeId is not null && request.AssigneeId != row.AssigneeId)
            {
                if (!await database.Users.AnyAsync(user => user.Id == request.AssigneeId && user.EmailConfirmed && !user.Disabled, token)) { return Results.Conflict(); }
                if (request.AssigneeId != actor.User.Id) { notifier.Notify([request.AssigneeId], "ticket_assigned", "Size talep atandı: " + row.Subject, "/tickets/" + row.Id); }
            }
            var now = clock.GetUtcNow();
            if (request.Priority != row.Priority) { row.DueAt = row.CreatedAt + Sla(request.Priority); }
            row.Status = request.Status; row.Priority = request.Priority; row.AssigneeId = request.AssigneeId; row.UpdatedAt = now; row.Version = Guid.NewGuid();
            sessions.Audit(actor.User.Id, "ticket", id.ToString(), "ticket_updated");
            try { await database.SaveChangesAsync(token); } catch (DbUpdateConcurrencyException) { return Results.StatusCode(412); }
            await transaction.CommitAsync(token); context.Response.Headers.ETag = "\"" + row.Version.ToString("N") + "\""; return Results.NoContent();
        }).RequireAuthorization(AdminPermissions.TicketsManage);
        group.MapPost("/{id:guid}/comments", async (Guid id, AdminTicketRequest request, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, AdminNotifier notifier, TimeProvider clock) =>
        {
            if (request.Body is not { Length: >= 1 and <= 4000 } || string.IsNullOrWhiteSpace(request.Body)) { return AdminResults.Invalid("body"); }
            var token = context.RequestAborted;
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (!actor.Permissions.Contains(AdminPermissions.TicketsManage)) { return Results.Forbid(); }
            var row = await database.Tickets.SingleOrDefaultAsync(item => item.Id == id, token); if (row is null) { return Results.NotFound(); }
            if (await database.TicketComments.CountAsync(item => item.TicketId == id, token) >= 200) { return Results.Conflict(); }
            var now = clock.GetUtcNow();
            database.TicketComments.Add(new() { TicketId = id, AuthorId = actor.User.Id, Body = request.Body.Trim(), CreatedAt = now });
            row.UpdatedAt = now; row.Version = Guid.NewGuid();
            if (row.AssigneeId is not null && row.AssigneeId != actor.User.Id) { notifier.Notify([row.AssigneeId], "ticket_comment", "Talebe yorum eklendi: " + row.Subject, "/tickets/" + row.Id); }
            sessions.Audit(actor.User.Id, "ticket", id.ToString(), "ticket_commented");
            await database.SaveChangesAsync(token); return Results.NoContent();
        }).RequireAuthorization(AdminPermissions.TicketsManage);
    }
    private static async Task<IResult> CreateAsync(AdminTicketRequest request, bool bulk, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, AdminNotifier notifier, TimeProvider clock)
    {
        string priority = request.Priority ?? "normal", targetType = request.TargetType ?? "none";
        string[] targets = bulk ? request.TargetIds ?? [] : request.TargetId is null ? [] : [request.TargetId];
        if (request.Subject is not { Length: >= 3 and <= 200 } || request.Subject.Any(char.IsControl) || !Priorities.Contains(priority) || !Targets.Contains(targetType)
            || bulk && (targets.Length is < 1 or > 50 || targetType == "none") || targets.Any(item => !Guid.TryParse(item, out _)) || targetType == "none" && targets.Length > 0
            || request.Body is { Length: > 4000 } || request.AssigneeId is { } assignee && !Guid.TryParse(assignee, out _)) { return AdminResults.Invalid("$"); }
        var token = context.RequestAborted;
        var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
        if (request.AssigneeId is not null && !await database.Users.AnyAsync(user => user.Id == request.AssigneeId && user.EmailConfirmed && !user.Disabled, token)) { return Results.Conflict(); }
        var now = clock.GetUtcNow(); var ids = new List<Guid>();
        foreach (string? target in targets.Length == 0 ? new string?[] { null } : targets.Distinct().Select(item => (string?)Guid.Parse(item).ToString()))
        {
            var ticket = new AdminTicket { Subject = request.Subject.Trim(), Priority = priority, TargetType = targetType, TargetId = target, AssigneeId = request.AssigneeId, CreatedBy = actor.User.Id, CreatedAt = now, UpdatedAt = now, DueAt = now + Sla(priority) };
            database.Tickets.Add(ticket); ids.Add(ticket.Id);
            if (!string.IsNullOrWhiteSpace(request.Body)) { database.TicketComments.Add(new() { TicketId = ticket.Id, AuthorId = actor.User.Id, Body = request.Body.Trim(), CreatedAt = now }); }
            sessions.Audit(actor.User.Id, "ticket", ticket.Id.ToString(), "ticket_created");
        }
        if (request.AssigneeId is not null && request.AssigneeId != actor.User.Id) { notifier.Notify([request.AssigneeId], "ticket_assigned", (ids.Count > 1 ? ids.Count + " talep atandı: " : "Size talep atandı: ") + request.Subject.Trim(), ids.Count > 1 ? "/tickets" : "/tickets/" + ids[0]); }
        await database.SaveChangesAsync(token);
        return Results.Json(new { ids }, statusCode: 201);
    }
    private static object View(AdminTicket row, DateTimeOffset now, string? assigneeEmail) => new
    {
        row.Id,
        row.Subject,
        row.Status,
        row.Priority,
        row.AssigneeId,
        assigneeEmail,
        row.TargetType,
        row.TargetId,
        row.CreatedBy,
        row.CreatedAt,
        row.UpdatedAt,
        row.DueAt,
        overdue = row.DueAt < now && row.Status is "open" or "pending",
        version = row.Version.ToString("N")
    };
}
