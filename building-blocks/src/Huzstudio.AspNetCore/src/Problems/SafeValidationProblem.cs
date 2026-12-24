using Microsoft.AspNetCore.Mvc;

namespace Huzstudio.AspNetCore;

internal sealed class SafeValidationProblem(ApiValidationError[] errors) : ProblemDetails
{
    internal ApiValidationError[] SafeErrors { get; } = errors;
}
