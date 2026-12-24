using Microsoft.AspNetCore.Http.Features;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Huzstudio.Platform.Hosting;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Huzstudio.Platform.Api;

internal static class OrganizationManagementEndpoints
{
    internal static void MapOrganizations(this WebApplication app)
    {
        app.MapDineProductAccess();
        app.MapPlatformControls();
        app.MapMethods("/internal/admin/v1/platform/{**route}", ["GET", "POST", "PUT", "DELETE"], async (string route, HttpContext context, ManagementAssertion assertions, OrganizationsDbContext database, OrganizationManagementService management, PlatformControlService controls) =>
        {
            bool write = context.Request.Method != "GET"; string? control = PlatformControlService.Scope(route, write);
            string scope = control ?? (route == "billing-owners" && !write ? "platform-billing-owners.read" : write ? "platform-organizations.manage" : "platform-organizations.read");
            if (route.Length > 256 || context.Request.QueryString.ToString().Length > 8192 || context.Request.ContentLength > 16384) { return Results.BadRequest(); }
            var bodySize = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (bodySize is { IsReadOnly: false }) { bodySize.MaxRequestBodySize = 16384; }
            using var stream = new MemoryStream(); await context.Request.Body.CopyToAsync(stream, context.RequestAborted); byte[] body = stream.ToArray();
            string header = context.Request.Headers.Authorization.ToString();
            string? actor = header.StartsWith("Bearer ", StringComparison.Ordinal) ? await assertions.ValidateAsync(header[7..], scope, context.Request.Method, context.Request.Path + context.Request.QueryString,
                body.Length == 0 ? "" : Convert.ToHexString(SHA256.HashData(body))) : null;
            if (actor is null) { return Results.Unauthorized(); }
            await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted);
            if (write)
            {
                await database.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({719946282L})", context.RequestAborted);
                database.Receipts.Add(new() { Id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(header))) });
                try { await database.SaveChangesAsync(context.RequestAborted); }
                catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }) { return Results.Conflict(); }
            }
            IResult result;
            try { result = control is not null ? await controls.ExecuteAsync(route, actor, context, body) : await management.ExecuteAsync(route, actor, context, body); }
            catch (JsonException) { return Results.BadRequest(); }
            catch (DbUpdateConcurrencyException) { return Results.StatusCode(412); }
            if (result is IStatusCodeHttpResult { StatusCode: >= 400 }) { return result; }
            await transaction.CommitAsync(context.RequestAborted); return result;
        });
    }
}
