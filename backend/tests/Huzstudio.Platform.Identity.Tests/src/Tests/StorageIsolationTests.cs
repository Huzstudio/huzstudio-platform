using Huzstudio.Platform.Identity.PublicApi;
using Huzstudio.Platform.Identity.AdminApi;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Npgsql;
using OpenIddict.Abstractions;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class StorageIsolationTests
{
    [TestMethod]
    public async Task Same_email_password_and_confirmation_state_are_independent()
    {
        await using var users = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME");
        await using var admins = new IdentityStoreFixture<AdminUser, AdminIdentityDbContext>("ADMIN_RUNTIME");
        string email = Guid.NewGuid().ToString("N") + "@example.invalid";
        var publicManager = users.Services.GetRequiredService<UserManager<PublicUser>>();
        var adminManager = admins.Services.GetRequiredService<UserManager<AdminUser>>();
        string publicPassword = "Aa!9" + Guid.NewGuid().ToString("N");
        string adminPassword = "Bb!8" + Guid.NewGuid().ToString("N");
        PublicUser publicUser = new() { Email = email, UserName = email };
        AdminUser adminUser = new() { Email = email, UserName = email };
        Assert.IsTrue((await publicManager.CreateAsync(publicUser, publicPassword)).Succeeded);
        Assert.IsTrue((await adminManager.CreateAsync(adminUser, adminPassword)).Succeeded);
        Assert.IsFalse(await publicManager.CheckPasswordAsync(publicUser, adminPassword));
        Assert.IsFalse(await adminManager.CheckPasswordAsync(adminUser, publicPassword));
        Assert.IsFalse(publicUser.EmailConfirmed);
        Assert.IsFalse(adminUser.EmailConfirmed);
        // Internal store update proves persistence isolation, not a delivered verification-email flow.
        publicUser.EmailConfirmed = true;
        Assert.IsTrue((await publicManager.UpdateAsync(publicUser)).Succeeded);
        Assert.IsFalse((await adminManager.FindByEmailAsync(email))!.EmailConfirmed);
        Assert.IsTrue(publicManager.Options.SignIn.RequireConfirmedEmail);
        Assert.IsTrue(adminManager.Options.SignIn.RequireConfirmedEmail);
        // A database constraint also protects against concurrent duplicate-email writes.
        var database = users.Services.GetRequiredService<PublicIdentityDbContext>();
        database.Users.Add(new PublicUser { Email = email, NormalizedEmail = publicUser.NormalizedEmail, UserName = Guid.NewGuid().ToString("N") });
        DbUpdateException duplicate = await Assert.ThrowsAsync<DbUpdateException>(async () => await database.SaveChangesAsync());
        Assert.AreEqual(PostgresErrorCodes.UniqueViolation, ((PostgresException)duplicate.InnerException!).SqlState);
    }

    [TestMethod]
    public async Task OpenIddict_client_records_and_migration_histories_are_separate()
    {
        await using var users = new IdentityStoreFixture<PublicUser, PublicIdentityDbContext>("PUBLIC_RUNTIME");
        await using var admins = new IdentityStoreFixture<AdminUser, AdminIdentityDbContext>("ADMIN_RUNTIME");
        var publicManager = users.Services.GetRequiredService<IOpenIddictApplicationManager>();
        var adminManager = admins.Services.GetRequiredService<IOpenIddictApplicationManager>();
        string client = Guid.NewGuid().ToString("N");
        await publicManager.CreateAsync(new OpenIddictApplicationDescriptor { ClientId = client, ClientType = OpenIddictConstants.ClientTypes.Public, DisplayName = "public-probe" });
        Assert.IsNull(await adminManager.FindByClientIdAsync(client));
        await adminManager.CreateAsync(new OpenIddictApplicationDescriptor { ClientId = client, ClientType = OpenIddictConstants.ClientTypes.Public, DisplayName = "admin-probe" });
        Assert.AreEqual("public-probe", await publicManager.GetDisplayNameAsync((await publicManager.FindByClientIdAsync(client))!));
        Assert.AreEqual("admin-probe", await adminManager.GetDisplayNameAsync((await adminManager.FindByClientIdAsync(client))!));
        var publicDb = users.Services.GetRequiredService<PublicIdentityDbContext>();
        var adminDb = admins.Services.GetRequiredService<AdminIdentityDbContext>();
        Assert.IsFalse((await publicDb.Database.GetPendingMigrationsAsync()).Any());
        Assert.IsFalse((await adminDb.Database.GetPendingMigrationsAsync()).Any());
        Assert.AreEqual(9, (await publicDb.Database.GetAppliedMigrationsAsync()).Count());
        Assert.AreEqual(7, (await adminDb.Database.GetAppliedMigrationsAsync()).Count());
        Assert.IsFalse(publicDb.Database.HasPendingModelChanges());
        Assert.IsFalse(adminDb.Database.HasPendingModelChanges());
    }

    [TestMethod]
    public async Task Runtime_cannot_change_schema_or_connect_to_other_identity_database()
    {
        foreach (string variable in new[] { "PUBLIC_RUNTIME", "ADMIN_RUNTIME" })
        {
            string? value = Environment.GetEnvironmentVariable(variable);
            if (value is null) { Assert.Inconclusive("Run identity verification script."); }
            await using NpgsqlConnection connection = new(value);
            await connection.OpenAsync();
            await using NpgsqlCommand command = new("CREATE TABLE forbidden_probe(id integer)", connection);
            PostgresException denied = await Assert.ThrowsAsync<PostgresException>(async () => await command.ExecuteNonQueryAsync());
            Assert.AreEqual(PostgresErrorCodes.InsufficientPrivilege, denied.SqlState);
            string other = variable == "PUBLIC_RUNTIME" ? "ADMIN_RUNTIME" : "PUBLIC_RUNTIME";
            NpgsqlConnectionStringBuilder target = new(Environment.GetEnvironmentVariable(other));
            NpgsqlConnectionStringBuilder cross = new(value) { Host = target.Host, Port = target.Port, Database = target.Database };
            await using NpgsqlConnection crossConnection = new(cross.ConnectionString);
            PostgresException rejected = await Assert.ThrowsAsync<PostgresException>(async () => await crossConnection.OpenAsync());
            Assert.AreEqual(PostgresErrorCodes.InvalidPassword, rejected.SqlState);
        }
    }
}
