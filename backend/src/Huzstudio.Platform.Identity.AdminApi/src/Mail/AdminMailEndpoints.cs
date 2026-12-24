using Microsoft.AspNetCore.Http.Features;
namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminMailEndpoints
{
    internal static void MapAdminMail(this WebApplication app)
    {
        foreach (var route in new[] { ("GET", "overview"), ("GET", "messages"), ("POST", "messages"), ("POST", "messages/{id:guid}/retry"), ("POST", "messages/{id:guid}/cancel") })
        {
            bool write = route.Item1 == "POST";
            string permission = !write ? AdminPermissions.MailRead : route.Item2 == "messages" ? AdminPermissions.MailSend : AdminPermissions.MailManage;
            string scope = !write ? "public-mail.read" : route.Item2 == "messages" ? "public-mail.send" : "public-mail.manage";
            var endpoint = app.MapMethods("/admin/v1/mail/" + route.Item2, [route.Item1], async (HttpContext context, AdminSessionService sessions, AdminIdentityDbContext database, PublicDirectoryClient client) =>
            {
                if (context.Request.QueryString.ToString().Length > 8192 || context.Request.ContentLength > 16384) { return Results.BadRequest(); }
                var limit = context.Features.Get<IHttpMaxRequestBodySizeFeature>(); if (limit is { IsReadOnly: false }) { limit.MaxRequestBodySize = 16384; }
                await using var transaction = await database.Database.BeginTransactionAsync(context.RequestAborted);
                if (write) { await AdminSecurityLock.AcquireAsync(database, context.RequestAborted); }
                var actor = await sessions.ActorAsync(context); if (actor is null) { return Results.Unauthorized(); }
                if (!actor.Permissions.Contains(permission)) { return Results.Forbid(); }
                using var stream = new MemoryStream(); await context.Request.Body.CopyToAsync(stream, context.RequestAborted);
                string path = context.Request.Path.ToString()["/admin/v1/mail/".Length..];
                var result = await client.SendAsync(actor.User.Id, scope, new(context.Request.Method), "/internal/admin/v1/mail/" + path + context.Request.QueryString,
                    stream.ToArray(), context.Request.Headers.IfMatch.ToString(), context, context.RequestAborted);
                sessions.Audit(actor.User.Id, "mail", context.Request.RouteValues["id"]?.ToString(), write ? "mail_command" : "mail_read",
                    result is IStatusCodeHttpResult { StatusCode: >= 400 } ? "rejected" : "success");
                await database.SaveChangesAsync(context.RequestAborted); await transaction.CommitAsync(context.RequestAborted); return result;
            }).RequireAuthorization(permission);
            if (write) { endpoint.AddEndpointFilter<AdminCsrfFilter>(); }
        }
    }
}
