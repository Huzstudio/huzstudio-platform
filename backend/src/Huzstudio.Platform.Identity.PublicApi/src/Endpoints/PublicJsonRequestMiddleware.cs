using Microsoft.AspNetCore.Http.Features;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class PublicJsonRequestMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        long maximum = context.Request.Path == "/auth/v1/profile/photo" ? 12 * 1024 * 1024 : 16384;
        if (context.Request.ContentLength > maximum) { context.Response.StatusCode = 413; return; }
        var size = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (size is { IsReadOnly: false }) { size.MaxRequestBodySize = maximum; }
        await next(context);
    }
}
