using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace Huzstudio.AspNetCore;

internal sealed class ApiIngressMiddleware(RequestDelegate next, ApiProtectionPolicy policy)
{
    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.XContentTypeOptions = "nosniff";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            if (policy.Options.RequireHttps && context.Request.IsHttps)
            {
                context.Response.Headers.StrictTransportSecurity = "max-age=15552000";
            }
            if (!context.Response.Headers.ContainsKey("Cache-Control"))
            {
                context.Response.Headers.CacheControl = "no-store";
            }
            return Task.CompletedTask;
        });
        if (!policy.Hosts.Contains(context.Request.Host.Host) ||
            (policy.Options.RequireHttps && !context.Request.IsHttps))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }
        if (context.Request.Headers.ContentEncoding.Any(encoding =>
            !string.Equals(encoding, "identity", StringComparison.OrdinalIgnoreCase)))
        {
            context.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
            return;
        }
        if (context.Request.ContentLength > policy.Options.MaxRequestBodyBytes)
        {
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            return;
        }
        IHttpMaxRequestBodySizeFeature? size = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (size is { IsReadOnly: false })
        {
            size.MaxRequestBodySize = policy.Options.MaxRequestBodyBytes;
        }
        Stream original = context.Request.Body;
        context.Request.Body = new LimitedRequestBodyStream(original, policy.Options.MaxRequestBodyBytes);
        try
        {
            await next(context);
        }
        finally
        {
            context.Request.Body = original;
        }
    }
}
