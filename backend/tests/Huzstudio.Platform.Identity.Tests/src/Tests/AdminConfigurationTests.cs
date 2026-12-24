using Huzstudio.Platform.Identity.AdminApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class AdminConfigurationTests
{
    [TestMethod]
    public void AdminRejectsLocalDeliveryInProductionAndSharedPublicKeyDirectory()
    {
        string directory = Directory.CreateTempSubdirectory("admin-private-").FullName;
        if (!OperatingSystem.IsWindows()) { File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute); }
        try
        {
            var production = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
            production.Configuration["AdminIdentity:Directory"] = directory;
            production.Configuration["AdminDelivery:Mode"] = "Local";
            Assert.ThrowsExactly<InvalidOperationException>(() => production.AddAdminAuthentication());
            var development = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
            development.Configuration["AdminIdentity:Directory"] = directory;
            development.Configuration["IdentityKeys:Directory"] = directory;
            Assert.ThrowsExactly<InvalidOperationException>(() => development.AddAdminAuthentication());
            development.Configuration["AdminIdentity:Directory"] = "relative-directory";
            Assert.ThrowsExactly<InvalidOperationException>(() => development.AddAdminAuthentication());
        }
        finally { Directory.Delete(directory, recursive: true); }
    }
    [TestMethod]
    public void ProtectedCursorCannotCrossActorPurposeOrProtectionProvider()
    {
        var codec = new AdminCursorCodec(new EphemeralDataProtectionProvider(), TimeProvider.System);
        string cursor = codec.Encode("roles", "actor-one", DateTimeOffset.UtcNow, Guid.NewGuid().ToString());
        Assert.IsTrue(codec.TryDecode(cursor, "roles", "actor-one", out _));
        Assert.IsFalse(codec.TryDecode(cursor, "roles", "actor-two", out _));
        Assert.IsFalse(codec.TryDecode(cursor, "audit", "actor-one", out _));
        Assert.IsFalse(new AdminCursorCodec(new EphemeralDataProtectionProvider(), TimeProvider.System).TryDecode(cursor, "roles", "actor-one", out _));
        Assert.IsFalse(codec.TryDecode("tampered", "roles", "actor-one", out _));
    }
}
