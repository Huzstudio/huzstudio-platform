using Microsoft.AspNetCore.Mvc;

namespace Huzstudio.AspNetCore;

internal static class ProblemCatalog
{
    internal static ProblemDetails Create(int status, string traceId, ApiValidationError[]? errors = null)
    {
        (string code, string title) = errors is not null
            ? ("validation_failed", "Request validation failed.")
            : status switch
            {
                400 => ("invalid_request", "The request is invalid."),
                401 => ("authentication_required", "Authentication is required."),
                403 => ("access_denied", "Access is denied."),
                404 => ("resource_not_found", "The resource was not found."),
                405 => ("method_not_allowed", "The method is not allowed."),
                406 => ("not_acceptable", "The response format is not acceptable."),
                409 => ("conflict", "The request conflicts with the current state."),
                412 => ("precondition_failed", "The precondition failed."),
                413 => ("payload_too_large", "The request payload is too large."),
                415 => ("unsupported_media_type", "The request media type is not supported."),
                429 => ("rate_limit_exceeded", "The request rate limit was exceeded."),
                500 => ("internal_error", "An unexpected error occurred."),
                502 => ("bad_gateway", "The upstream response is invalid."),
                503 => ("service_unavailable", "The service is temporarily unavailable."),
                504 => ("gateway_timeout", "The upstream request timed out."),
                _ => ("http_error", "The HTTP request failed.")
            };
        ProblemDetails problem = new()
        {
            Status = status,
            Title = title,
            Type = "urn:huzstudio:problem:" + code.Replace('_', '-')
        };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = traceId;
        if (errors is not null)
        {
            problem.Extensions["errors"] = errors;
        }
        return problem;
    }
}
