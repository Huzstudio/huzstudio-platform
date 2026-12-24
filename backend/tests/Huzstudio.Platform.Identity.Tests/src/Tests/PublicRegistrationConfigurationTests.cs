using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class PublicRegistrationConfigurationTests
{
    [TestMethod]
    [DataRow("Production")]
    [DataRow("Staging")]
    public void Local_confirmation_delivery_cannot_be_enabled_outside_development(string environment)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        Assert.ThrowsExactly<InvalidOperationException>(() => builder.AddPublicRegistration());
    }

    [TestMethod]
    public void Development_requires_an_absolute_private_directory()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Registration:LocalDirectory"] = "relative-directory" });
        Assert.ThrowsExactly<InvalidOperationException>(() => builder.AddPublicRegistration());
        string directory = Directory.CreateTempSubdirectory("confirmation-permissions-").FullName;
        try
        {
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead);
                builder.Configuration["Registration:LocalDirectory"] = directory;
                Assert.ThrowsExactly<InvalidOperationException>(() => builder.AddPublicRegistration());
            }
        }
        finally { Directory.Delete(directory, recursive: true); }
    }
}
