using Microsoft.AspNetCore.Authorization;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed record AdminPermissionRequirement(string Permission) : IAuthorizationRequirement;
