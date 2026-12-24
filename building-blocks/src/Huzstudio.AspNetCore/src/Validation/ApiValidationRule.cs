namespace Huzstudio.AspNetCore;

/// <summary>Safe built-in input rules, without caller-supplied messages or attempted values.</summary>
public enum ApiValidationRule
{
    /// <summary>The input is invalid.</summary>
    Invalid,
    /// <summary>A required value is missing.</summary>
    Required,
    /// <summary>The input is outside the documented range.</summary>
    OutOfRange
}
