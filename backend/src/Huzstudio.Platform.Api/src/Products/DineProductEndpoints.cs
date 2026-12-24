using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Api;

internal static class DineProductEndpoints
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    internal static void MapDineProductAccess(this WebApplication app)
    {
        if (app.Environment.IsDevelopment()) { app.MapOpenApi(); }
        app.MapPost("/internal/products/v1/dine/public-access", PublicAccessAsync).Accepts<DinePublicAccessRequest>("application/json").Produces<DinePublicAccessResponse>().ProducesProblem(400).ProducesProblem(401);
        app.MapPost("/internal/products/v1/dine/access", AccessAsync).Accepts<DineAccessRequest>("application/json").Produces<DineOrganizationResponse>().ProducesProblem(400).ProducesProblem(401).ProducesProblem(404);
        app.MapGet("/internal/products/v1/dine/organizations", ListAsync).Produces<DineOrganizationPage>().ProducesProblem(400).ProducesProblem(401);
        app.MapGet("/internal/products/v1/dine/organizations/{organizationId:guid}", ReadOrganizationAsync).Produces<DineOrganizationResponse>().ProducesProblem(400).ProducesProblem(401).ProducesProblem(404);
        app.MapPost("/internal/products/v1/dine/organizations", CreateAsync).Accepts<DineOrganizationRequest>("application/json").Produces<DineOrganizationResponse>(201).Produces<DineOrganizationResponse>().ProducesProblem(400).ProducesProblem(401).ProducesProblem(409);
    }
    private static IQueryable<DineOrganizationResponse> Visible(OrganizationsDbContext database, string subject) =>
        from member in database.Members.AsNoTracking()
        join organization in database.Organizations.AsNoTracking() on member.OrganizationId equals organization.Id
        join access in database.Access.AsNoTracking() on organization.Id equals access.OrganizationId
        join product in database.Products.AsNoTracking() on access.ProductId equals product.Id
        where member.UserId == subject && !organization.Disabled && product.Id == "dine" && !product.Disabled
        select new DineOrganizationResponse { OrganizationId = organization.Id, Name = organization.Name, Role = member.Role, CanRead = true, CanWrite = member.Role == "Owner" || member.Role == "Administrator" };

    private static async Task<IResult> PublicAccessAsync(HttpContext context, DineProductServiceKey key, OrganizationsDbContext database)
    {
        if (!key.Valid(context)) { return Results.Unauthorized(); }
        var request = await ReadAsync<DinePublicAccessRequest>(context);
        if (request is null || request.OrganizationId == Guid.Empty) { return Results.BadRequest(); }
        bool enabled = await (from organization in database.Organizations.AsNoTracking()
                              join access in database.Access.AsNoTracking() on organization.Id equals access.OrganizationId
                              join product in database.Products.AsNoTracking() on access.ProductId equals product.Id
                              where organization.Id == request.OrganizationId && !organization.Disabled && product.Id == "dine" && !product.Disabled
                              select organization.Id).AnyAsync(context.RequestAborted);
        return Results.Ok(new DinePublicAccessResponse(request.OrganizationId, enabled));
    }

    private static async Task<IResult> AccessAsync(HttpContext context, DineProductServiceKey key, OrganizationsDbContext database)
    {
        if (!key.Valid(context)) { return Results.Unauthorized(); }
        var request = await ReadAsync<DineAccessRequest>(context);
        if (request is null || !Subject(request.Subject, out var subject) || request.OrganizationId == Guid.Empty) { return Results.BadRequest(); }
        var access = await Visible(database, subject).SingleOrDefaultAsync(row => row.OrganizationId == request.OrganizationId, context.RequestAborted);
        if (access is null) { return Results.NotFound(); }
        return request.Write && !access.CanWrite ? Results.StatusCode(403) : Results.Ok(access);
    }

    private static async Task<IResult> ReadOrganizationAsync(Guid organizationId, HttpContext context, DineProductServiceKey key, OrganizationsDbContext database)
    {
        if (!key.Valid(context)) { return Results.Unauthorized(); }
        if (context.Request.Query.Keys.Any(name => name != "subject") || context.Request.Query.Any(row => row.Value.Count != 1)
            || !Subject(context.Request.Query["subject"], out var subject)) { return Results.BadRequest(); }
        var row = await Visible(database, subject).SingleOrDefaultAsync(row => row.OrganizationId == organizationId, context.RequestAborted);
        return row is null ? Results.NotFound() : Results.Ok(row);
    }
    private static async Task<IResult> ListAsync(HttpContext context, DineProductServiceKey key, OrganizationsDbContext database, IDataProtectionProvider protection)
    {
        if (!key.Valid(context)) { return Results.Unauthorized(); }
        if (context.Request.Query.Keys.Any(name => name is not ("subject" or "pageSize" or "cursor"))
            || context.Request.Query.Any(row => row.Value.Count != 1)
            || !Subject(context.Request.Query["subject"], out var subject)) { return Results.BadRequest(); }
        int size = 25;
        if (context.Request.Query.TryGetValue("pageSize", out var page) && (!int.TryParse(page, out size) || size is < 1 or > 100)) { return Results.BadRequest(); }
        Guid? after = null; var protector = protection.CreateProtector("Huzstudio.Dine.Organizations.Cursor.v1");
        if (context.Request.Query.TryGetValue("cursor", out var cursor))
        {
            if (cursor.ToString().Length is < 1 or > 4096) { return Results.BadRequest(); }
            try
            {
                var value = JsonSerializer.Deserialize<DineOrganizationCursor>(protector.Unprotect(cursor.ToString()), Json);
                if (value is null || value.Subject != subject || value.PageSize != size || value.ExpiresAt <= DateTimeOffset.UtcNow) { return Results.BadRequest(); }
                after = value.After;
            }
            catch (Exception error) when (error is CryptographicException or JsonException or FormatException) { return Results.BadRequest(); }
        }
        var query = Visible(database, subject);
        if (after is not null) { query = query.Where(row => row.OrganizationId.CompareTo(after.Value) > 0); }
        var rows = await query.OrderBy(row => row.OrganizationId).Take(size + 1).ToArrayAsync(context.RequestAborted);
        return Results.Ok(new DineOrganizationPage(rows.Take(size).ToArray(),
            rows.Length > size ? protector.Protect(JsonSerializer.Serialize(new DineOrganizationCursor(subject, rows[size - 1].OrganizationId, size, DateTimeOffset.UtcNow.AddMinutes(15)), Json)) : null));
    }

    private static async Task<IResult> CreateAsync(HttpContext context, DineProductServiceKey key, OrganizationsDbContext database)
    {
        if (!key.Valid(context)) { return Results.Unauthorized(); }
        var request = await ReadAsync<DineOrganizationRequest>(context);
        if (request is null || !Subject(request.Subject, out var subject) || request.RequestId == Guid.Empty
            || string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 200 || request.Name.Any(char.IsControl)) { return Results.BadRequest(); }
        string name = request.Name.Trim(); string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name)));
        var token = context.RequestAborted;
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        // Share the management writer lock, so disable/revoke cannot interleave a provision decision.
        await database.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(719946282)", token);
        if (!await database.Products.AnyAsync(row => row.Id == "dine" && !row.Disabled, token)) { return Results.StatusCode(503); }
        var receipt = await database.DineProvisions.SingleOrDefaultAsync(row => row.Subject == subject && row.RequestId == request.RequestId, token);
        if (receipt is not null)
        {
            if (receipt.RequestHash != hash) { return Results.Conflict(); }
            var existing = await Visible(database, subject).SingleOrDefaultAsync(row => row.OrganizationId == receipt.OrganizationId, token);
            return existing is null ? Results.NotFound() : Results.Ok(existing);
        }
        if (await database.Members.CountAsync(row => row.UserId == subject, token) >= 100) { return Results.Conflict(); }
        var organization = new Organization { Name = name };
        database.Organizations.Add(organization);
        database.Members.Add(new() { OrganizationId = organization.Id, UserId = subject, Role = "Owner" });
        database.Access.Add(new() { OrganizationId = organization.Id, ProductId = "dine" });
        database.DineProvisions.Add(new() { Subject = subject, RequestId = request.RequestId, OrganizationId = organization.Id, RequestHash = hash });
        database.Audit.Add(new() { ActorId = subject, Action = "dine_organization_created", TargetId = organization.Id.ToString() });
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
        return Results.Created("/internal/products/v1/dine/organizations/" + organization.Id + "?subject=" + subject, new DineOrganizationResponse { OrganizationId = organization.Id, Name = organization.Name, Role = "Owner", CanRead = true, CanWrite = true });
    }

    private static bool Subject(string? input, out string subject)
    {
        subject = "";
        if (!Guid.TryParseExact(input, "D", out var id) || id == Guid.Empty) { return false; }
        subject = id.ToString(); return true;
    }
    private static async Task<T?> ReadAsync<T>(HttpContext context) where T : class
    {
        if (!context.Request.HasJsonContentType()) { throw new BadHttpRequestException("JSON is required.", 415); }
        var limit = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (limit is { IsReadOnly: false }) { limit.MaxRequestBodySize = 16384; }
        using var body = new MemoryStream(); byte[] buffer = new byte[4096];
        while (true)
        {
            int read = await context.Request.Body.ReadAsync(buffer, context.RequestAborted);
            if (read == 0) { break; }
            if (body.Length + read > 16384) { throw new BadHttpRequestException("Request exceeds the product contract.", 413); }
            await body.WriteAsync(buffer.AsMemory(0, read), context.RequestAborted);
        }
        try { return JsonSerializer.Deserialize<T>(body.ToArray(), Json); }
        catch (JsonException) { return null; }
    }
}
