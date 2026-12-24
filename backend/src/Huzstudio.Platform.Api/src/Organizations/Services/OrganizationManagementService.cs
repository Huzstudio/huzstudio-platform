using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Api;

internal sealed class OrganizationManagementService(OrganizationsDbContext database, IDataProtectionProvider protection)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static bool Name(string? value, int limit) => value is not null && !string.IsNullOrWhiteSpace(value) && value.Length <= limit && !value.Any(char.IsControl);
    internal async Task<IResult> ExecuteAsync(string route, string actor, HttpContext context, byte[] body)
    {
        string[] path = route.Split('/'); string method = context.Request.Method; var token = context.RequestAborted;
        if (path is ["billing-owners"] && method == "GET")
        {
            string[] ids = context.Request.Query["ids"].ToString().Split(',');
            if (context.Request.Query.Count != 1 || ids.Length is < 1 or > 25 || ids.Any(x => !Guid.TryParseExact(x, "D", out _))) { return Results.BadRequest(); }
            var organizations = ids.Select(Guid.Parse).Distinct().ToArray();
            var owners = await database.Members.AsNoTracking().Where(x => organizations.Contains(x.OrganizationId) && x.Role == "Owner").OrderBy(x => x.OrganizationId).ThenBy(x => x.UserId).Select(x => new { x.OrganizationId, x.UserId }).Take(2501).ToArrayAsync(token);
            if (owners.Length > 2500) { return Results.StatusCode(503); }
            return Results.Ok(new { items = organizations.Select(id => new { organizationId = id, userIds = owners.Where(x => x.OrganizationId == id).Take(5).Select(x => x.UserId), truncated = owners.Count(x => x.OrganizationId == id) > 5 }) });
        }
        if (path is ["user-memberships", var memberId] && method == "GET")
        {
            if (!Guid.TryParseExact(memberId, "D", out _) || context.Request.Query.Count != 0) { return Results.BadRequest(); }
            var rows = await (from membership in database.Members.AsNoTracking()
                              join organization in database.Organizations.AsNoTracking() on membership.OrganizationId equals organization.Id
                              where membership.UserId == memberId
                              orderby organization.Name
                              select new { organizationId = organization.Id, organization.Name, organization.Disabled, membership.Role }).Take(100).ToArrayAsync(token);
            var ids = rows.Select(row => row.organizationId).ToArray();
            var access = await database.Access.AsNoTracking().Where(row => ids.Contains(row.OrganizationId)).ToArrayAsync(token);
            return Results.Ok(new { items = rows.Select(row => new { row.organizationId, row.Name, row.Disabled, row.Role, products = access.Where(item => item.OrganizationId == row.organizationId).Select(item => item.ProductId).Order() }) });
        }
        if (path is ["organizations"] && method == "GET" && context.Request.Query.ContainsKey("search"))
        {
            string search = context.Request.Query["search"].ToString().Trim();
            if (search.Length is < 1 or > 100 || search.Any(char.IsControl) || context.Request.Query.ContainsKey("cursor") || context.Request.Query.Keys.Any(key => key is not ("search" or "pageSize"))) { return Results.BadRequest(); }
            int limit = int.TryParse(context.Request.Query["pageSize"], out int requested) ? requested : 25; if (limit is < 1 or > 25) { return Results.BadRequest(); }
            string pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            var matches = await database.Organizations.AsNoTracking().Where(row => EF.Functions.ILike(row.Name, pattern) || row.Id.ToString() == search).OrderBy(row => row.Name).Take(limit).ToArrayAsync(token);
            return Results.Ok(new { items = matches, nextCursor = (string?)null });
        }
        if (path is ["organizations"] && method == "GET")
        {
            if (context.Request.Query.ContainsKey("pageSize") && !int.TryParse(context.Request.Query["pageSize"], out _)) { return Results.BadRequest(); }
            int size = int.TryParse(context.Request.Query["pageSize"], out int parsed) ? parsed : 25; if (size is < 1 or > 100) { return Results.BadRequest(); }
            var protector = protection.CreateProtector("Huzstudio.Organizations.Cursor.v1"); Guid? after = null;
            if (context.Request.Query.TryGetValue("cursor", out var input))
            {
                if (input.ToString().Length > 4096) { return Results.BadRequest(); }
                try
                {
                    var value = JsonSerializer.Deserialize<OrganizationCursor>(protector.Unprotect(input.ToString()));
                    if (value is null || value.Actor != actor || value.ExpiresAt <= DateTimeOffset.UtcNow || !Guid.TryParse(value.LastId, out var last)) { return Results.BadRequest(); }
                    after = last;
                }
                catch (Exception error) when (error is System.Security.Cryptography.CryptographicException or JsonException or FormatException) { return Results.BadRequest(); }
            }
            var query = database.Organizations.AsNoTracking(); if (after is not null) { query = query.Where(row => row.Id.CompareTo(after.Value) > 0); }
            var rows = await query.OrderBy(row => row.Id).Take(size + 1).ToArrayAsync(token);
            return Results.Ok(new { items = rows.Take(size), nextCursor = rows.Length > size ? protector.Protect(JsonSerializer.Serialize(new OrganizationCursor(actor, rows[size - 1].Id.ToString(), DateTimeOffset.UtcNow.AddMinutes(15)))) : null });
        }
        if (path is ["products"] && method == "GET") { return Results.Ok(await database.Products.AsNoTracking().OrderBy(row => row.Id).Take(100).ToArrayAsync(token)); }
        if (path.Length >= 2 && path[0] == "organizations" && Guid.TryParse(path[1], out var id))
        {
            var organization = await database.Organizations.SingleOrDefaultAsync(row => row.Id == id, token); if (organization is null) { return Results.NotFound(); }
            if (method == "GET" && path.Length == 2)
            {
                context.Response.Headers.ETag = ETag(organization.Version);
                return Results.Ok(new OrganizationDetail(organization, await database.Members.AsNoTracking().Where(row => row.OrganizationId == id).OrderBy(row => row.UserId).Take(100).ToArrayAsync(token),
                    await database.Access.Where(row => row.OrganizationId == id).OrderBy(row => row.ProductId).Select(row => row.ProductId).Take(64).ToArrayAsync(token)));
            }
            var condition = Precondition(context, organization.Version); if (condition is not null) { return condition; }
            if (path.Length == 2 && method == "PUT")
            {
                var request = JsonSerializer.Deserialize<OrganizationUpdateRequest>(body, Json);
                if (request is null || !Name(request.Name, 200) || request.Disabled is null) { return Results.BadRequest(); }
                organization.Name = request.Name!.Trim(); organization.Disabled = request.Disabled.Value;
            }
            else if (path.Length == 4 && path[2] == "members" && Guid.TryParse(path[3], out _) && method is "PUT" or "DELETE")
            {
                string userId = path[3]; var member = await database.Members.SingleOrDefaultAsync(row => row.OrganizationId == id && row.UserId == userId, token);
                string? role = method == "DELETE" ? null : JsonSerializer.Deserialize<MembershipRequest>(body, Json)?.Role;
                if (method == "PUT" && role is not ("Owner" or "Administrator" or "Member")) { return Results.BadRequest(); }
                if (member?.Role == "Owner" && role != "Owner" && await database.Members.CountAsync(row => row.OrganizationId == id && row.Role == "Owner", token) <= 1) { return Results.Conflict(); }
                if (method == "DELETE") { if (member is null) { return Results.NotFound(); } database.Members.Remove(member); }
                else if (member is null)
                {
                    if (await database.Members.CountAsync(row => row.OrganizationId == id, token) >= 100) { return Results.Conflict(); }
                    database.Members.Add(new() { OrganizationId = id, UserId = userId, Role = role! });
                }
                else { member.Role = role!; }
            }
            else if (path.Length == 4 && path[2] == "products" && ProductId(path[3]) && method is "PUT" or "DELETE")
            {
                string productId = path[3]; var access = await database.Access.SingleOrDefaultAsync(row => row.OrganizationId == id && row.ProductId == productId, token);
                if (method == "DELETE") { if (access is null) { return Results.NotFound(); } database.Access.Remove(access); }
                else
                {
                    if (!await database.Products.AnyAsync(row => row.Id == productId && !row.Disabled, token)) { return Results.Conflict(); }
                    if (access is null)
                    {
                        if (await database.Access.CountAsync(row => row.OrganizationId == id, token) >= 64) { return Results.Conflict(); }
                        database.Access.Add(new() { OrganizationId = id, ProductId = productId });
                    }
                }
            }
            else { return Results.NotFound(); }
            organization.Version = Guid.NewGuid(); await SaveAsync(actor, "organization_changed", id.ToString(), token); context.Response.Headers.ETag = ETag(organization.Version); return Results.NoContent();
        }
        if (path is ["organizations"] && method == "POST")
        {
            var request = JsonSerializer.Deserialize<OrganizationRequest>(body, Json);
            if (request is null || !Name(request.Name, 200) || !Guid.TryParse(request.OwnerUserId, out _)) { return Results.BadRequest(); }
            var organization = new Organization { Name = request.Name!.Trim() }; database.Organizations.Add(organization);
            database.Members.Add(new() { OrganizationId = organization.Id, UserId = request.OwnerUserId!, Role = "Owner" });
            await SaveAsync(actor, "organization_created", organization.Id.ToString(), token); return Results.Created("/admin/v1/organizations/" + organization.Id, new { id = organization.Id });
        }
        if (path is ["products"] && method == "POST")
        {
            var request = JsonSerializer.Deserialize<ProductRequest>(body, Json);
            if (request is null || !ProductId(request.Id) || !Name(request.Name, 100) || request.Disabled is null) { return Results.BadRequest(); }
            if (await database.Products.AnyAsync(row => row.Id == request.Id, token) || await database.Products.CountAsync(token) >= 100) { return Results.Conflict(); }
            database.Products.Add(new() { Id = request.Id!, Name = request.Name!.Trim(), Disabled = request.Disabled.Value }); await SaveAsync(actor, "product_created", request.Id!, token); return Results.Created("/admin/v1/products/" + request.Id, new { id = request.Id });
        }
        if (path.Length == 2 && path[0] == "products" && ProductId(path[1]) && method is "GET" or "PUT")
        {
            var product = await database.Products.SingleOrDefaultAsync(row => row.Id == path[1], token); if (product is null) { return Results.NotFound(); }
            if (method == "GET") { context.Response.Headers.ETag = ETag(product.Version); return Results.Ok(product); }
            var condition = Precondition(context, product.Version); if (condition is not null) { return condition; }
            var request = JsonSerializer.Deserialize<ProductRequest>(body, Json);
            if (request is null || !Name(request.Name, 100) || request.Disabled is null) { return Results.BadRequest(); }
            product.Name = request.Name!.Trim(); product.Disabled = request.Disabled.Value; product.Version = Guid.NewGuid(); await SaveAsync(actor, "product_updated", product.Id, token); context.Response.Headers.ETag = ETag(product.Version); return Results.NoContent();
        }
        return Results.NotFound();
    }
    private async Task SaveAsync(string actor, string action, string target, CancellationToken token)
    { database.Audit.Add(new() { ActorId = actor, Action = action, TargetId = target }); await database.SaveChangesAsync(token); }
    internal static bool ProductId(string? value) => value is { Length: >= 2 and <= 64 } && value[0] is >= 'a' and <= 'z' && value.All(character => character is >= 'a' and <= 'z' or >= '0' and <= '9' or '-');
    private static string ETag(Guid value) => "\"" + value.ToString("N") + "\"";
    private static IResult? Precondition(HttpContext context, Guid value) => !context.Request.Headers.ContainsKey("If-Match") ? Results.StatusCode(428) : context.Request.Headers.IfMatch.ToString() != ETag(value) ? Results.StatusCode(412) : null;
}
