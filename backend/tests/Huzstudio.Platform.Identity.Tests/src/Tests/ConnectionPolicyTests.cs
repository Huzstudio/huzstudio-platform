using Huzstudio.Platform.Identity.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Npgsql;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class ConnectionPolicyTests
{
    [TestMethod]
    public void Missing_or_invalid_configuration_fails_without_echoing_the_value()
    {
        Assert.ThrowsExactly<ArgumentException>(() => IdentityConnectionPolicy.Validate(null, true));
        string synthetic = "synthetic-private-value";
        var failure = Assert.ThrowsExactly<ArgumentException>(() => IdentityConnectionPolicy.Validate(synthetic, true));
        Assert.IsFalse(failure.ToString().Contains(synthetic, StringComparison.Ordinal));
        Assert.ThrowsExactly<ArgumentException>(() => IdentityConnectionPolicy.Validate("Host=localhost;Database=test", true));
    }
    [TestMethod]
    public void Pool_timeout_and_diagnostic_bounds_override_connection_input()
    {
        string value = "Host=localhost;Database=test;Username=test;Password=synthetic;MaxPoolSize=1000;Timeout=100;Include Error Detail=true;Log Parameters=true";
        var result = new NpgsqlConnectionStringBuilder(IdentityConnectionPolicy.Validate(value, true));
        Assert.AreEqual(10, result.MaxPoolSize);
        Assert.AreEqual(3, result.Timeout);
        Assert.AreEqual(5, result.CommandTimeout);
        Assert.IsFalse(result.IncludeErrorDetail);
        Assert.IsFalse(result.LogParameters);
    }
    [TestMethod]
    public void Non_development_requires_verified_database_tls()
    {
        string value = "Host=localhost;Database=test;Username=test;Password=synthetic;SSL Mode=Disable";
        Assert.ThrowsExactly<ArgumentException>(() => IdentityConnectionPolicy.Validate(value, false));
        Assert.IsNotNull(IdentityConnectionPolicy.Validate(value.Replace("Disable", "VerifyFull", StringComparison.Ordinal), false));
    }
}
