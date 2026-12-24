using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Huzstudio.AspNetCore;

/// <summary>Explicit Minimal API results implementing the shared JSON and error contracts.</summary>
public static class HuzstudioApiResults
{
    /// <summary>Creates a safe common HTTP error. Product-specific error catalogues are not included.</summary>
    public static IResult Problem(int statusCode)
    {
        if (statusCode is < 400 or > 599)
        {
            throw new ArgumentOutOfRangeException(nameof(statusCode));
        }
        return new SafeResult(new ProblemDetails { Status = statusCode });
    }

    /// <summary>Creates a safe validation response from static fields and built-in rules.</summary>
    public static IResult Validation(params ApiValidationFailure[] failures)
    {
        ArgumentNullException.ThrowIfNull(failures);
        if (failures.Length is < 1 or > 100)
        {
            throw new ArgumentException("Provide between 1 and 100 validation failures.");
        }
        ApiValidationError[] errors = failures.Select(failure =>
        {
            if (failure is null || string.IsNullOrEmpty(failure.Field) || failure.Field.Length > 128 ||
                failure.Field.Any(character => !char.IsAsciiLetterOrDigit(character) &&
                    character is not '.' and not '_' and not '[' and not ']' and not '$'))
            {
                throw new ArgumentException("Use a static contract field path for validation.");
            }
            (string code, string message) = failure.Rule switch
            {
                ApiValidationRule.Invalid => ("invalid", "The input is invalid."),
                ApiValidationRule.Required => ("required", "This field is required."),
                ApiValidationRule.OutOfRange => ("out_of_range", "The input is outside the allowed range."),
                _ => throw new ArgumentException("The validation rule is not supported.")
            };
            return new ApiValidationError(failure.Field, code, message);
        }).ToArray();
        return new SafeResult(new SafeValidationProblem(errors) { Status = 400 });
    }

    /// <summary>Creates a 200 JSON result with explicit Accept negotiation; no success envelope is added.</summary>
    public static IResult Json<T>(T value) => new NegotiatedJsonResult<T>(value);




}
