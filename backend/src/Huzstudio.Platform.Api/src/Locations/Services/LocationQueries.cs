using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Api;

internal static class LocationQueries
{
    internal static IQueryable<LocationEntry> Visible(OrganizationsDbContext database) => database.Locations.AsNoTracking().Where(row => row.SourcePresent && !row.Disabled
        && !database.Locations.Any(ancestor => row.Ancestors.Contains(ancestor.Id) && (ancestor.Disabled || !ancestor.SourcePresent)));

    internal static async Task<IResult> ReadAsync(HttpContext context, OrganizationsDbContext database, bool administration, long? id = null)
    {
        var token = context.RequestAborted;
        var dataset = await database.LocationDatasets.AsNoTracking().SingleOrDefaultAsync(row => row.Id == 1, token);
        if (dataset is null) { return Results.StatusCode(503); }
        if (context.Request.Query.Keys.Any(key => key is not ("country" or "parentId" or "kind" or "q" or "after" or "pageSize"))
            || context.Request.Query.Any(item => item.Value.Count != 1)) { return Results.BadRequest(); }
        var query = administration ? database.Locations.AsNoTracking() : Visible(database);
        if (id is not null)
        {
            var row = await query.SingleOrDefaultAsync(row => row.Id == id, token);
            if (row is null) { return Results.NotFound(); }
            context.Response.Headers.ETag = "\"" + row.Version.ToString("N") + "\"";
            return Results.Ok(LocationResponse.From(row));
        }
        string country = context.Request.Query["country"].ToString().ToUpperInvariant(), kind = context.Request.Query["kind"].ToString(), search = context.Request.Query["q"].ToString().Trim().ToUpperInvariant();
        if (country.Length != 0 && (country.Length != 2 || country.Any(value => !char.IsAsciiLetter(value))) || search.Length > 100 || search.Any(char.IsControl)
            || kind.Length != 0 && kind is not ("country" or "administrative" or "locality")) { return Results.BadRequest(); }
        if (!long.TryParse(context.Request.Query["after"].FirstOrDefault() ?? "0", out long after) || after < 0
            || !int.TryParse(context.Request.Query["pageSize"].FirstOrDefault() ?? "50", out int size) || size is < 1 or > 100) { return Results.BadRequest(); }
        if (search.Length > 0 && (search.Length < 2 || country.Length == 0 && kind != "country")) { return Results.BadRequest(); }
        if (country.Length > 0) { query = query.Where(row => row.CountryCode == country); }
        if (context.Request.Query.ContainsKey("parentId"))
        {
            if (!long.TryParse(context.Request.Query["parentId"], out long parent) || parent <= 0) { return Results.BadRequest(); }
            query = query.Where(row => row.ParentId == parent);
        }
        else if (country.Length == 0 && kind.Length == 0) { kind = "country"; }
        if (kind.Length > 0) { query = query.Where(row => row.Kind == kind); }
        if (search.Length > 0) { query = query.Where(row => row.SearchName.StartsWith(search)); }
        var rows = await query.Where(row => row.Id > after).OrderBy(row => row.Id).Take(size + 1).ToArrayAsync(token);
        context.Response.Headers["X-Location-Source"] = "GeoNames; CC-BY-4.0";
        return Results.Ok(new { items = rows.Take(size).Select(LocationResponse.From), nextCursor = rows.Length > size ? rows[size - 1].Id.ToString(System.Globalization.CultureInfo.InvariantCulture) : null, snapshotId = dataset.SnapshotId, attribution = "Data by GeoNames, CC BY 4.0", sourceUrl = "https://www.geonames.org/" });
    }
}
