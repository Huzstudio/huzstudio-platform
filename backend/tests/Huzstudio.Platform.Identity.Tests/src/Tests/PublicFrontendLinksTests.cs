using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class PublicFrontendLinksTests
{
    [TestMethod]
    [DataRow("http://auth.example.com", false)]
    [DataRow("https://user:password@auth.example.com", false)]
    [DataRow("https://auth.example.com/other", false)]
    [DataRow("https://auth.example.com/?redirect=evil", false)]
    [DataRow("https://auth.example.com/#fragment", false)]
    public void Untrusted_origins_are_rejected(string origin, bool development)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["PublicAuth:FrontendOrigin"] = origin }).Build();
        Assert.ThrowsExactly<InvalidOperationException>(() => PublicFrontendLinks.Create(configuration, development));
    }

    [TestMethod]
    [DataRow("confirmation", "/verify-email")]
    [DataRow("password-reset", "/reset-password")]
    [DataRow("email-change", "/verify-email-change")]
    public void Purpose_specific_links_keep_encoded_credentials_out_of_query(string purpose, string path)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["PublicAuth:FrontendOrigin"] = "https://auth.example.com" }).Build();
        var links = PublicFrontendLinks.Create(configuration, false);
        var message = new ConfirmationMessage("synthetic@example.invalid", Guid.NewGuid().ToString(), "synthetic+token/with=special&chars", DateTimeOffset.UtcNow.AddMinutes(20), purpose);
        var uri = new Uri(links.For(message)!);
        Assert.AreEqual("auth.example.com", uri.Host);
        Assert.AreEqual(path, uri.AbsolutePath);
        Assert.AreEqual(string.Empty, uri.Query);
        Assert.IsTrue(uri.Fragment.Contains(Uri.EscapeDataString(message.Token), StringComparison.Ordinal));
        Assert.IsNull(new PublicFrontendLinks(null).For(message));
    }
}
