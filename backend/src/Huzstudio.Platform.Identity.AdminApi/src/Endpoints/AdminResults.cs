using Huzstudio.AspNetCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminResults
{
    internal static IResult Invalid(string field) => HuzstudioApiResults.Validation(new ApiValidationFailure(field, ApiValidationRule.Invalid));
    internal static IResult Denied() => Results.StatusCode(403);
    internal static string ETag(string? stamp) => "\"" + stamp + "\"";
    internal static IResult? Precondition(HttpContext context, string? stamp) => context.Request.Headers.IfMatch.Count == 0 ? Results.StatusCode(428)
        : context.Request.Headers.IfMatch.ToString() != ETag(stamp) ? Results.StatusCode(412) : null;
}
