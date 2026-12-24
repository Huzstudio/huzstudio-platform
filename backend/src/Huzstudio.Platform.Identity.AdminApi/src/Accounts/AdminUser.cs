using Microsoft.AspNetCore.Identity;

namespace Huzstudio.Platform.Identity.AdminApi;

public sealed class AdminUser : IdentityUser
{
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public bool Disabled { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
