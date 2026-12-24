using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

/// <summary>Deployment history recorded by the server-side deploy scripts through an HMAC-signed, loopback-only ingest endpoint.</summary>
internal static partial class AdminDeploymentEndpoints
{
    [GeneratedRegex("^[a-z][a-z0-9-]{1,63}$", RegexOptions.CultureInvariant)] private static partial Regex Name();
    [GeneratedRegex("^[0-9a-f]{7,64}$|^[A-Za-z0-9._:@/-]{1,64}$", RegexOptions.CultureInvariant)] private static partial Regex Revision();
    internal static void AddDeploymentIngest(this WebApplicationBuilder builder)
    {
        string? key = builder.Configuration["Deployments:IngestKey"];
        if (!string.IsNullOrEmpty(key) && Convert.FromBase64String(key).Length < 32) { throw new InvalidOperationException("Deployment ingest requires a separate 32-byte key."); }
    }
    internal static void MapAdminDeployments(this WebApplication app)
    {
        app.MapPost("/internal/deployments/v1/events", async (HttpContext context, AdminIdentityDbContext database, IConfiguration config, TimeProvider clock) =>
        {
            string? key = config["Deployments:IngestKey"];
            // Never reachable through the public reverse proxy; the host also rejects non-loopback callers.
            if (string.IsNullOrEmpty(key) || context.Connection.RemoteIpAddress is not { } remote || !System.Net.IPAddress.IsLoopback(remote) && !IsPrivate(remote)) { return Results.NotFound(); }
            if (context.Request.ContentLength is null or > 4096) { return Results.BadRequest(); }
            using var buffer = new MemoryStream(); await context.Request.Body.CopyToAsync(buffer, context.RequestAborted); byte[] body = buffer.ToArray();
            if (body.Length > 4096) { return Results.BadRequest(); }
            string time = context.Request.Headers["X-Deploy-Time"].ToString(), signature = context.Request.Headers["X-Deploy-Signature"].ToString();
            var now = clock.GetUtcNow();
            if (!long.TryParse(time, NumberStyles.None, CultureInfo.InvariantCulture, out long seconds) || Math.Abs(now.ToUnixTimeSeconds() - seconds) > 60 || signature.Length != 64) { return Results.Unauthorized(); }
            byte[] expected = HMACSHA256.HashData(Convert.FromBase64String(key), Encoding.UTF8.GetBytes("huzstudio-deploy.v1\n" + time + "\n" + Convert.ToHexString(SHA256.HashData(body))));
            byte[] supplied; try { supplied = Convert.FromHexString(signature); } catch (FormatException) { return Results.Unauthorized(); }
            if (!CryptographicOperations.FixedTimeEquals(expected, supplied)) { return Results.Unauthorized(); }
            AdminDeploymentEvent? input; try { input = JsonSerializer.Deserialize<AdminDeploymentEvent>(body, new JsonSerializerOptions(JsonSerializerDefaults.Web)); } catch (JsonException) { return Results.BadRequest(); }
            if (input is null || input.Status is not ("started" or "succeeded" or "failed" or "rolled_back") || input.Actor is { Length: > 100 } || input.Detail is { Length: > 200 }
                || input.Actor?.Any(char.IsControl) == true || input.Detail?.Any(char.IsControl) == true) { return Results.BadRequest(); }
            AdminDeployment? row = input.Id is { } id ? await database.Deployments.SingleOrDefaultAsync(item => item.Id == id, context.RequestAborted) : null;
            if (row is null)
            {
                if (input.Service is null || !Name().IsMatch(input.Service) || input.Revision is null || !Revision().IsMatch(input.Revision) || input.Environment is null || !Name().IsMatch(input.Environment)) { return Results.BadRequest(); }
                row = new() { Id = input.Id ?? Guid.NewGuid(), Service = input.Service, Revision = input.Revision, Environment = input.Environment, StartedAt = now };
                database.Deployments.Add(row);
            }
            row.Status = input.Status; row.Actor = input.Actor ?? row.Actor; row.Detail = input.Detail ?? row.Detail;
            if (input.Status != "started") { row.FinishedAt = now; }
            await database.SaveChangesAsync(context.RequestAborted);
            return Results.Json(new { id = row.Id }, statusCode: 202);
        }).AllowAnonymous();
        app.MapGet("/admin/v1/deployments", async (string? service, string? cursor, HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, AdminCursorCodec cursors) =>
        {
            var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
            if (service is not null && !Name().IsMatch(service)) { return Results.BadRequest(); }
            string kind = "deployments:" + service;
            if (!cursors.TryDecode(cursor, kind, actor.User.Id, out var after)) { return Results.BadRequest(); }
            var query = database.Deployments.AsNoTracking();
            if (service is not null) { query = query.Where(row => row.Service == service); }
            if (after is not null) { var id = Guid.Parse(after.Id); query = query.Where(row => EF.Functions.LessThan(ValueTuple.Create(row.StartedAt, row.Id), ValueTuple.Create(after.Time, id))); }
            var rows = await query.OrderByDescending(row => row.StartedAt).ThenByDescending(row => row.Id).Take(26).ToArrayAsync(context.RequestAborted);
            var page = rows.Take(25).ToArray();
            var services = await database.Deployments.AsNoTracking().Select(row => row.Service).Distinct().OrderBy(name => name).Take(50).ToArrayAsync(context.RequestAborted);
            var latest = await database.Deployments.AsNoTracking().Where(row => row.Status == "succeeded").GroupBy(row => row.Service)
                .Select(group => group.OrderByDescending(row => row.StartedAt).First()).ToArrayAsync(context.RequestAborted);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new
            {
                items = page.Select(row => new { row.Id, row.Service, row.Revision, row.Environment, row.Status, row.Actor, row.Detail, row.StartedAt, row.FinishedAt }),
                nextCursor = rows.Length > 25 ? cursors.Encode(kind, actor.User.Id, page[^1].StartedAt, page[^1].Id.ToString()) : null,
                services,
                current = latest.Select(row => new { row.Service, row.Revision, row.Environment, row.StartedAt, row.FinishedAt })
            });
        }).RequireAuthorization(AdminPermissions.DeploymentsRead);
    }
    private static bool IsPrivate(System.Net.IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) { address = address.MapToIPv4(); }
        byte[] bytes = address.GetAddressBytes();
        return address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && (bytes[0] == 10 || bytes[0] == 172 && bytes[1] is >= 16 and <= 31 || bytes[0] == 192 && bytes[1] == 168);
    }
}
