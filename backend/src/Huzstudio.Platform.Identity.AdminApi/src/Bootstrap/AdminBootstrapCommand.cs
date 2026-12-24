using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Huzstudio.Platform.Identity.AdminApi;

internal static class AdminBootstrapCommand
{
    internal static async Task<int?> ExecuteAsync(WebApplication app, string[] args)
    {
        if (args is not ["--bootstrap"] and not ["--renew-root-invitation"]) { return null; }
        try { return await ExecuteSetupAsync(app, args); }
        catch (Exception)
        {
            Console.Error.WriteLine("Admin setup failed or is already initialized; check private configuration and bootstrap state. No credentials were logged."); return 1;
        }
    }
    private static async Task<int?> ExecuteSetupAsync(WebApplication app, string[] args)
    {
        if (args is ["--renew-root-invitation"])
        {
            await using var renewalScope = app.Services.CreateAsyncScope();
            var renewalDatabase = renewalScope.ServiceProvider.GetRequiredService<AdminIdentityDbContext>();
            using var renewalDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await using var renewalTransaction = await renewalDatabase.Database.BeginTransactionAsync(renewalDeadline.Token);
            await AdminSecurityLock.AcquireAsync(renewalDatabase, renewalDeadline.Token);
            string? root = await renewalDatabase.Bootstrap.Select(row => row.RootUserId).SingleOrDefaultAsync(renewalDeadline.Token);
            var owner = root is null ? null : await renewalDatabase.Users.SingleOrDefaultAsync(user => user.Id == root, renewalDeadline.Token);
            if (owner is null || owner.EmailConfirmed || owner.Disabled) { throw new InvalidOperationException("Only an existing pending root invitation may be renewed."); }
            await renewalScope.ServiceProvider.GetRequiredService<AdminChallengeService>().QueueInvitationAsync(owner, false, renewalDeadline.Token);
            renewalScope.ServiceProvider.GetRequiredService<AdminSessionService>().Audit(null, "administrator", owner.Id, "root_invitation_renewal_requested");
            await renewalDatabase.SaveChangesAsync(renewalDeadline.Token); await renewalTransaction.CommitAsync(renewalDeadline.Token);
            Console.WriteLine("Pending root invitation renewal processed with cooldown; no account or password was created."); return 0;
        }
        if (args is not ["--bootstrap"]) { return null; }
        string? email = app.Configuration["AdminBootstrap:Email"];
        if (!AdminInput.Email(email)) { throw new InvalidOperationException("An explicit valid AdminBootstrap__Email is required; no password is accepted."); }
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AdminIdentityDbContext>();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30)); var token = deadline.Token;
        await using var transaction = await database.Database.BeginTransactionAsync(token); await AdminSecurityLock.AcquireAsync(database, token);
        if (await database.Bootstrap.AnyAsync(token) || await database.Users.AnyAsync(token) || await database.Roles.AnyAsync(token))
        { throw new InvalidOperationException("Admin bootstrap is already initialized or the database is not empty; no changes were made."); }
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>(); var users = scope.ServiceProvider.GetRequiredService<UserManager<AdminUser>>();
        await AddRoleAsync(roles, database, AdminSecurityPolicy.RootRole, "SuperAdmin", "Protected platform owner.", AdminPermissions.All, token);
        await AddRoleAsync(roles, database, AdminSecurityPolicy.ViewerRole, "Viewer", "Read-only administration.", AdminPermissions.ReadOnly, token);
        await AddRoleAsync(roles, database, AdminSecurityPolicy.ManagerRole, "AccessManager", "Delegated access management; cannot administer the root.", AdminPermissions.AccessManagement, token);
        var user = new AdminUser { Email = email!.Trim(), UserName = email.Trim(), FirstName = "Huzstudio", LastName = "Administrator" };
        if (!(await users.CreateAsync(user)).Succeeded || !(await users.AddToRoleAsync(user, "SuperAdmin")).Succeeded) { throw new InvalidOperationException("Admin bootstrap could not create the pending owner."); }
        database.Bootstrap.Add(new() { RootUserId = user.Id });
        scope.ServiceProvider.GetRequiredService<AdminSessionService>().Audit(null, "administrator", user.Id, "root_bootstrapped");
        await scope.ServiceProvider.GetRequiredService<AdminChallengeService>().QueueInvitationAsync(user, true, token);
        await database.SaveChangesAsync(token); await transaction.CommitAsync(token);
        Console.WriteLine("Pending super admin created once; finish the private invitation to set the first password."); return 0;
    }
    private static async Task AddRoleAsync(RoleManager<IdentityRole> roles, AdminIdentityDbContext database, string id, string name, string description, IEnumerable<string> permissions, CancellationToken token)
    {
        var role = new IdentityRole(name) { Id = id };
        if (!(await roles.CreateAsync(role)).Succeeded) { throw new InvalidOperationException("Admin system role creation failed."); }
        database.RoleDefinitions.Add(new() { RoleId = id, Description = description, IsBuiltIn = true });
        foreach (string permission in permissions) { database.RoleClaims.Add(new() { RoleId = id, ClaimType = AdminPermissions.ClaimType, ClaimValue = permission }); }
        await database.SaveChangesAsync(token);
    }
}
