using Microsoft.EntityFrameworkCore;
using Huzstudio.Platform.Media;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class PublicProfileService(PublicIdentityDbContext database, IImageStore images, PlatformLocationSelectionValidator locations)
{
    internal async Task<IResult> ReadAsync(PublicUser user, HttpContext context)
    {
        var profile = await database.Profiles.AsNoTracking().SingleOrDefaultAsync(row => row.UserId == user.Id, context.RequestAborted);
        if (profile is null) { return Results.NotFound(); }
        context.Response.Headers.ETag = ETag(profile.Version);
        return Results.Ok(new PublicProfileResponse(user.Id, user.Email, user.EmailConfirmed, profile.FirstName, profile.LastName,
            profile.BirthDate, profile.CountryId, profile.AdministrativeAreaId, profile.AdministrativeDistrictId,
            profile.LegacyCountryCode is not null || profile.LegacyCity is not null || profile.LegacyDistrict is not null,
            profile.PhoneNumber, false, profile.PhotoKey != null));
    }
    internal async Task<IResult> UpdateAsync(PublicUser user, ProfileRequest request, HttpContext context)
    {
        if (!ProfileInput.Valid(request)) { return PublicAccountEndpoints.Invalid("profile"); }
        var profile = await database.Profiles.SingleOrDefaultAsync(row => row.UserId == user.Id, context.RequestAborted);
        if (profile is null) { return Results.NotFound(); }
        if (context.Request.Headers.IfMatch.Count == 0) { return Results.StatusCode(428); }
        if (context.Request.Headers.IfMatch.ToString() != ETag(profile.Version)) { return Results.StatusCode(412); }
        bool? validLocation = await locations.ValidateAsync(request, context.RequestAborted);
        if (validLocation is null) { return Results.StatusCode(503); }
        if (!validLocation.Value) { return PublicAccountEndpoints.Invalid("countryId"); }
        ProfileInput.Apply(profile, request);
        database.AuditEvents.Add(new() { UserId = user.Id, Event = "profile_updated" });
        try { await database.SaveChangesAsync(context.RequestAborted); }
        catch (DbUpdateConcurrencyException) { return Results.StatusCode(412); }
        context.Response.Headers.ETag = ETag(profile.Version); return Results.NoContent();
    }
    internal async Task<IResult> PhotoAsync(PublicUser user, byte[]? photo, HttpContext context)
    {
        var profile = await database.Profiles.SingleOrDefaultAsync(row => row.UserId == user.Id, context.RequestAborted);
        if (profile is null) { return Results.NotFound(); }
        if (context.Request.Headers.IfMatch.Count == 0) { return Results.StatusCode(428); }
        if (context.Request.Headers.IfMatch.ToString() != ETag(profile.Version)) { return Results.StatusCode(412); }
        if (!images.Available) { return Results.StatusCode(503); }
        string? key = photo is null ? null : "images/profiles/" + Guid.NewGuid().ToString("N") + ".webp";
        if (key is not null)
        {
            // Reserve cleanup ownership before external storage; a crash leaves a recoverable intent.
            database.PhotoObjects.Add(new() { Key = key });
            await database.SaveChangesAsync(context.RequestAborted);
            try { await images.PutAsync(key, photo!, context.RequestAborted); }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { throw; }
            catch (Exception) { return Results.StatusCode(503); }
        }
        await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted);
        if (key is not null)
        {
            var reserved = await database.PhotoObjects.FromSqlInterpolated($"SELECT * FROM \"PhotoObjects\" WHERE \"Key\" = {key} FOR UPDATE").AsNoTracking().SingleOrDefaultAsync(context.RequestAborted);
            if (reserved is null) { return Results.StatusCode(503); }
        }
        string? old = profile.PhotoKey;
        profile.PhotoKey = key; profile.Version = Guid.NewGuid();
        if (key is not null) { (await database.PhotoObjects.SingleAsync(row => row.Key == key, context.RequestAborted)).PendingDelete = false; }
        if (old is not null)
        {
            var retired = await database.PhotoObjects.SingleOrDefaultAsync(row => row.Key == old, context.RequestAborted);
            if (retired is not null) { retired.PendingDelete = true; }
        }
        database.AuditEvents.Add(new() { UserId = user.Id, Event = "profile_photo_changed" });
        try { await database.SaveChangesAsync(context.RequestAborted); }
        catch (DbUpdateConcurrencyException) { return Results.StatusCode(412); }
        await transaction.CommitAsync(context.RequestAborted);
        context.Response.Headers.ETag = ETag(profile.Version); return Results.NoContent();
    }
    internal async Task<IResult> ReadPhotoAsync(PublicUser user, HttpContext context)
    {
        string? key = await database.Profiles.Where(row => row.UserId == user.Id).Select(row => row.PhotoKey).SingleOrDefaultAsync(context.RequestAborted);
        if (key is null) { return Results.NotFound(); }
        if (!images.Available) { return Results.StatusCode(503); }
        try
        {
            byte[]? data = await images.ReadAsync(key, context.RequestAborted);
            return data is null ? Results.NotFound() : Results.File(data, "image/webp");
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { throw; }
        catch (Exception) { return Results.StatusCode(503); }
    }
    private static string ETag(Guid version) => "\"" + version.ToString("N") + "\"";
}
