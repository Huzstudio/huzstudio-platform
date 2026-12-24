using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Huzstudio.AspNetCore;

internal sealed class SafeProblemDetailsWriter : IProblemDetailsWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    // Always handle the response, including an empty body for incompatible Accept.
    // Returning false would let the framework fall back to an unsafe raw error body.
    public bool CanWrite(ProblemDetailsContext context) => true;

    public async ValueTask WriteAsync(ProblemDetailsContext context)
    {
        HttpContext http = context.HttpContext;
        if (http.Response.HasStarted)
        {
            throw new InvalidOperationException("The response has already started.");
        }
        int status = context.ProblemDetails.Status ?? http.Response.StatusCode;
        if (status is < 400 or > 599)
        {
            status = StatusCodes.Status500InternalServerError;
        }
        http.Response.StatusCode = status;
        string traceId = ApiTrace.GetId(http);
        http.Response.Headers[ApiTrace.HeaderName] = traceId;
        http.Response.ContentLength = null;
        if (!JsonAcceptance.Allows(http, problem: true) || HttpMethods.IsHead(http.Request.Method))
        {
            http.Response.ContentType = null;
            http.Response.ContentLength = 0;
            return;
        }

        ApiValidationError[]? errors = context.ProblemDetails switch
        {
            SafeValidationProblem safe when status == 400 => safe.SafeErrors,
            HttpValidationProblemDetails when status == 400 => [new("$", "invalid", "The input is invalid.")],
            _ => null
        };
        ProblemDetails problem = ProblemCatalog.Create(status, traceId, errors);
        await http.Response.WriteAsJsonAsync(problem, JsonOptions,
            "application/problem+json", http.RequestAborted);
    }
}
