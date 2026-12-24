using Microsoft.AspNetCore.Http.Features;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Huzstudio.AspNetCore;
using Huzstudio.Platform.Hosting;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Huzstudio.Platform.Api;

internal static class LocationEndpoints
{
    internal static void MapLocations(this WebApplication app)
    {
        app.MapGet("/locations/v1/entries", (HttpContext context, OrganizationsDbContext database) => LocationQueries.ReadAsync(context, database, false));
        app.MapGet("/locations/v1/entries/{id:long}", (long id, HttpContext context, OrganizationsDbContext database) => LocationQueries.ReadAsync(context, database, false, id));
        app.MapGet("/locations/v1/source", SourceAsync);
        app.MapPost("/locations/v1/selections/validate", ValidateSelectionAsync).Produces(204).ProducesProblem(400).ProducesProblem(503);
        foreach (string route in new[] { "/internal/admin/v1/locations/entries", "/internal/admin/v1/locations/entries/{id:long}", "/internal/admin/v1/locations/source" })
        {
            bool source = route.EndsWith("source", StringComparison.Ordinal);
            app.MapGet(route, async (HttpContext context, ManagementAssertion assertions, OrganizationsDbContext database) =>
            {
                string? actor = await ActorAsync(assertions, context, "platform-locations.read", []);
                if (actor is null) { return Results.Unauthorized(); }
                long? id = context.Request.RouteValues.TryGetValue("id", out var value) ? long.Parse(value!.ToString()!, System.Globalization.CultureInfo.InvariantCulture) : null;
                var result = source ? await SourceAsync(database, context) : await LocationQueries.ReadAsync(context, database, true, id);
                database.Audit.Add(new() { ActorId = actor, TargetId = id?.ToString() ?? "catalog", Action = "locations_read" }); await database.SaveChangesAsync(context.RequestAborted);
                return result;
            });
        }
        app.MapPut("/internal/admin/v1/locations/entries/{id:long}/status", async (long id, HttpContext context, ManagementAssertion assertions, OrganizationsDbContext database) =>
        {
            var limit = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (limit is { IsReadOnly: false }) { limit.MaxRequestBodySize = 1024; }
            using var body = new MemoryStream(); await context.Request.Body.CopyToAsync(body, context.RequestAborted); byte[] bytes = body.ToArray();
            if (bytes.Length > 1024) { return Results.BadRequest(); }
            string? actor = await ActorAsync(assertions, context, "platform-locations.manage", bytes);
            if (actor is null) { return Results.Unauthorized(); }
            LocationStatusRequest? request;
            try { request = JsonSerializer.Deserialize<LocationStatusRequest>(bytes, new JsonSerializerOptions(JsonSerializerDefaults.Web)); }
            catch (JsonException) { return Results.BadRequest(); }
            if (request?.Disabled is null) { return Results.BadRequest(); }
            var token = context.RequestAborted; await using var transaction = await database.Database.BeginTransactionAsync(token);
            await database.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(719946283)", token);
            var row = await database.Locations.SingleOrDefaultAsync(row => row.Id == id, token);
            if (row is null) { return Results.NotFound(); }
            if (!context.Request.Headers.ContainsKey("If-Match")) { return Results.StatusCode(428); }
            if (context.Request.Headers.IfMatch.ToString() != "\"" + row.Version.ToString("N") + "\"") { return Results.StatusCode(412); }
            database.Receipts.Add(new() { Id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(context.Request.Headers.Authorization.ToString()))) });
            row.Disabled = request.Disabled.Value; row.Version = Guid.NewGuid();
            database.Audit.Add(new() { ActorId = actor, TargetId = id.ToString(System.Globalization.CultureInfo.InvariantCulture), Action = row.Disabled ? "location_disabled" : "location_enabled" });
            try { await database.SaveChangesAsync(token); }
            catch (DbUpdateConcurrencyException) { return Results.StatusCode(412); }
            catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) { return Results.Conflict(); }
            await transaction.CommitAsync(token); context.Response.Headers.ETag = "\"" + row.Version.ToString("N") + "\"";
            return Results.NoContent();
        });
    }
    private static async Task<IResult> ValidateSelectionAsync(HttpContext context, OrganizationsDbContext database)
    {
        if (!context.Request.HasJsonContentType()) { return Results.StatusCode(415); }
        if (context.Request.ContentLength is > 1024) { return Results.StatusCode(413); }
        var limit = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (limit is { IsReadOnly: false }) { limit.MaxRequestBodySize = 1024; }
        using var body = new MemoryStream(); byte[] buffer = new byte[1025];
        while (true)
        {
            int read = await context.Request.Body.ReadAsync(buffer, context.RequestAborted);
            if (read == 0) { break; }
            if (body.Length + read > 1024) { return Results.StatusCode(413); }
            await body.WriteAsync(buffer.AsMemory(0, read), context.RequestAborted);
        }
        LocationSelectionRequest? request;
        try { request = JsonSerializer.Deserialize<LocationSelectionRequest>(body.ToArray(), new JsonSerializerOptions(JsonSerializerDefaults.Web)); }
        catch (JsonException) { return InvalidSelection(); }
        if (request?.CountryId is not > 0 || request.AdministrativeAreaId is <= 0 || request.AdministrativeDistrictId is <= 0
            || request.AdministrativeAreaId is null && request.AdministrativeDistrictId is not null) { return InvalidSelection(); }

        if (await database.LocationDatasets.AsNoTracking().AnyAsync(row => row.Id == 1, context.RequestAborted) == false)
        { return Results.StatusCode(503); }
        long[] ids = new[] { request.CountryId.Value, request.AdministrativeAreaId, request.AdministrativeDistrictId }
            .Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToArray();
        var rows = await LocationQueries.Visible(database).Where(row => ids.Contains(row.Id)).ToDictionaryAsync(row => row.Id, context.RequestAborted);
        if (rows.Count != ids.Length || !rows.TryGetValue(request.CountryId.Value, out var country)
            || country.Kind != "country" || country.Level != 0) { return InvalidSelection(); }
        if (request.AdministrativeAreaId is { } areaId)
        {
            if (!rows.TryGetValue(areaId, out var area) || area.Kind != "administrative" || area.Level != 1
                || area.CountryCode != country.CountryCode || !area.Ancestors.Contains(country.Id)) { return InvalidSelection(); }
            if (request.AdministrativeDistrictId is { } districtId
                && (!rows.TryGetValue(districtId, out var district) || district.Kind != "administrative" || district.Level != 2
                    || district.CountryCode != country.CountryCode || !district.Ancestors.Contains(area.Id) || !district.Ancestors.Contains(country.Id)))
            { return InvalidSelection(); }
        }
        return Results.NoContent();
    }
    private static IResult InvalidSelection() => HuzstudioApiResults.Validation(new ApiValidationFailure("$", ApiValidationRule.Invalid));
    private static async Task<IResult> SourceAsync(OrganizationsDbContext database, HttpContext context)
    {
        var row = await database.LocationDatasets.AsNoTracking().SingleOrDefaultAsync(row => row.Id == 1, context.RequestAborted);
        if (row is null) { return Results.StatusCode(503); }
        return Results.Ok(new
        {
            source = "GeoNames",
            license = "CC BY 4.0",
            sourceUrl = "https://www.geonames.org/",
            row.ImportedAt,
            row.Count,
            row.SnapshotId,
            manifest = JsonSerializer.Deserialize<JsonElement>(row.Manifest)
        });
    }
    private static async Task<string?> ActorAsync(ManagementAssertion assertions, HttpContext context, string scope, byte[] body)
    {
        string authorization = context.Request.Headers.Authorization.ToString();
        return authorization.StartsWith("Bearer ", StringComparison.Ordinal) ? await assertions.ValidateAsync(authorization[7..], scope, context.Request.Method,
            context.Request.Path + context.Request.QueryString, body.Length == 0 ? "" : Convert.ToHexString(SHA256.HashData(body))) : null;
    }
}
