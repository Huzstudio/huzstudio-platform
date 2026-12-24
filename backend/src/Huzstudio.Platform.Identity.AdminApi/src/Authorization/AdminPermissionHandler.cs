using Microsoft.AspNetCore.Authorization;

namespace Huzstudio.Platform.Identity.AdminApi;

internal sealed class AdminPermissionHandler(AdminSessionService sessions, IHttpContextAccessor accessor) : AuthorizationHandler<AdminPermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminPermissionRequirement requirement)
    {
        var http = context.Resource as HttpContext ?? accessor.HttpContext;
        var actor = http is null ? null : await sessions.ActorAsync(http);
        if (actor is not null && actor.Permissions.Contains(requirement.Permission)) { context.Succeed(requirement); }
    }
}
