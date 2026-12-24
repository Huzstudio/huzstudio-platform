namespace Huzstudio.AspNetCore;

internal sealed record ApiValidationError(string Field, string Code, string Message);
