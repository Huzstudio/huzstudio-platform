using Microsoft.AspNetCore.Http;

namespace Huzstudio.AspNetCore;

internal sealed class NegotiatedJsonResult<T>(T value) : IResult
{
    public Task ExecuteAsync(HttpContext httpContext)
    {
        if (!JsonAcceptance.Allows(httpContext, problem: false))
        {
            return HuzstudioApiResults.Problem(StatusCodes.Status406NotAcceptable).ExecuteAsync(httpContext);
        }
        if (HttpMethods.IsHead(httpContext.Request.Method))
        {
            httpContext.Response.StatusCode = StatusCodes.Status200OK;
            httpContext.Response.ContentType = "application/json";
            return Task.CompletedTask;
        }
        return Results.Json(value).ExecuteAsync(httpContext);
    }
}
