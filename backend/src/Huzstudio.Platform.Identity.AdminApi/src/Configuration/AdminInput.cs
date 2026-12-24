using System.ComponentModel.DataAnnotations;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminInput
{
    internal static bool Email(string? value) => value is { Length: > 0 and <= 254 } && !value.Any(char.IsControl) && new EmailAddressAttribute().IsValid(value.Trim());
    internal static bool Password(string? value) => value is { Length: >= 15 and <= 128 } && !string.IsNullOrWhiteSpace(value);
    internal static bool Name(string? value) => value is { Length: > 0 and <= 100 } && !string.IsNullOrWhiteSpace(value) && !value.Any(char.IsControl);
    internal static bool Challenge(string? id, string? value) => Guid.TryParse(id, out _) && value is { Length: > 0 and <= 4096 };
    internal static bool Permissions(string[]? values) => values is not null && values.Length <= AdminPermissions.All.Count && values.Distinct(StringComparer.Ordinal).Count() == values.Length && values.All(AdminPermissions.All.Contains);
    internal static bool RoleIds(string[]? values) => values is { Length: <= 16 } && values.Distinct(StringComparer.Ordinal).Count() == values.Length && values.All(value => Guid.TryParse(value, out _));
    internal static bool RoleName(string? value) => value is { Length: >= 3 and <= 64 } && char.IsAsciiLetter(value[0]) && value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_')
        && !new[] { "SuperAdmin", "AccessManager", "Viewer" }.Contains(value, StringComparer.OrdinalIgnoreCase);
    internal static bool Description(string? value) => value is { Length: <= 250 } && !value.Any(char.IsControl);
}
