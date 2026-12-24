namespace Huzstudio.AspNetCore;

/// <summary>A static contract field and rule. Never construct the field from user data.</summary>
public sealed record ApiValidationFailure(string Field, ApiValidationRule Rule);
