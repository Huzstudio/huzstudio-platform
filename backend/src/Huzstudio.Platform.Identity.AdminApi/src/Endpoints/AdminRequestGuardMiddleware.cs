namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class AdminRequestGuardMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Headers.ContainsKey("Authorization")) { context.Response.StatusCode = 401; return Task.CompletedTask; }
        return next(context);
    }
}
