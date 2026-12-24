using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Api;

/// <summary>Public, cacheable active announcements and service-authenticated flag evaluation for products.</summary>
internal static class PlatformControlEndpoints
{
    internal static void MapPlatformControls(this WebApplication app)
    {
        app.MapGet("/announcements/v1/active", async (string? product, HttpContext context, OrganizationsDbContext database) =>
        {
            product ??= "all";
            if (product != "all" && !OrganizationManagementService.ProductId(product)) { return Results.BadRequest(); }
            var now = DateTimeOffset.UtcNow;
            var rows = await database.Announcements.AsNoTracking().Where(row => row.StartsAt <= now && row.EndsAt > now && (row.Product == "all" || row.Product == product))
                .OrderByDescending(row => row.Severity == "critical").ThenByDescending(row => row.StartsAt).Take(3)
                .Select(row => new { row.Id, row.Severity, row.Message, row.StartsAt, row.EndsAt }).ToArrayAsync(context.RequestAborted);
            context.Response.Headers.CacheControl = "public, max-age=60";
            context.Response.Headers.AccessControlAllowOrigin = "*";
            return Results.Ok(new { items = rows });
        });
        app.MapGet("/internal/products/v1/feature-flags", async (string? product, Guid? organizationId, HttpContext context, DineProductServiceKey key, OrganizationsDbContext database) =>
        {
            if (!key.Valid(context)) { return Results.Unauthorized(); }
            if (product != "dine") { return Results.BadRequest(); }
            var flags = await database.FeatureFlags.AsNoTracking().OrderBy(row => row.Key).Take(200).ToArrayAsync(context.RequestAborted);
            return Results.Ok(new { items = flags.Where(flag => PlatformFeatureFlagEvaluator.Enabled(flag, product, organizationId)).Select(flag => flag.Key) });
        });
    }
}
