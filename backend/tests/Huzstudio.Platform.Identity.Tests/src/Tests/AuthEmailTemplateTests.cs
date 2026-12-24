using System.Net;
using System.Text.Json;
using Huzstudio.Platform.Identity.Hosting;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class AuthEmailTemplateTests
{
    [TestMethod]
    [DataRow("confirmation", "E-posta adresini doğrula")]
    [DataRow("password-reset", "Parolayı sıfırla")]
    [DataRow("email-change", "Yeni e-posta adresini doğrula")]
    public void Every_auth_email_uses_the_shared_design_with_purpose_specific_copy(string purpose, string label)
    {
        var content = PublicAuthEmailCatalog.ForPurpose(purpose);
        string html = AuthEmailTemplate.Render(content, "https://auth.example.invalid/action#userId=synthetic&token=synthetic%2Btoken");
        string decoded = WebUtility.HtmlDecode(html);
        Assert.IsTrue(decoded.Contains(content.Title, StringComparison.Ordinal));
        Assert.IsTrue(decoded.Contains(content.Description, StringComparison.Ordinal));
        Assert.IsTrue(decoded.Contains(content.Footer, StringComparison.Ordinal));
        Assert.IsTrue(decoded.Contains(label, StringComparison.Ordinal));
        Assert.IsTrue(html.Contains("lang=\"tr\"", StringComparison.Ordinal));
        Assert.IsFalse(html.Contains("lang=\"en\"", StringComparison.Ordinal));
        Assert.IsTrue(html.Contains("#f74d16", StringComparison.Ordinal));
        Assert.IsTrue(html.Contains("border-radius:12px", StringComparison.Ordinal));
        Assert.IsTrue(html.Contains("height:44px", StringComparison.Ordinal));
        Assert.IsTrue(html.Contains("userId=synthetic&amp;token=synthetic%2Btoken", StringComparison.Ordinal));
        Assert.IsFalse(html.Contains("{{", StringComparison.Ordinal));
        Assert.IsFalse(html.Contains("<script", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(html.Contains("<img", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public void Links_and_all_content_fields_are_encoded_and_unsafe_schemes_are_rejected()
    {
        var content = new AuthEmailContent("subject", "<img src=x>", "<script>unsafe</script>\nsecond line", "<svg>", "<iframe>");
        string html = AuthEmailTemplate.Render(content, "https://auth.example.invalid/action#token=\"<unsafe>&value");
        Assert.IsFalse(html.Contains("<unsafe>", StringComparison.Ordinal));
        Assert.IsFalse(html.Contains("<img", StringComparison.Ordinal));
        Assert.IsFalse(html.Contains("<script", StringComparison.Ordinal));
        Assert.IsFalse(html.Contains("<svg", StringComparison.Ordinal));
        Assert.IsFalse(html.Contains("<iframe", StringComparison.Ordinal));
        Assert.IsTrue(html.Contains("&quot;&lt;unsafe&gt;&amp;value", StringComparison.Ordinal));
        Assert.IsTrue(html.Contains("<br />second line", StringComparison.Ordinal));
        Assert.ThrowsExactly<ArgumentException>(() => AuthEmailTemplate.Render(content, "javascript:alert(1)"));
        Assert.ThrowsExactly<ArgumentException>(() => AuthEmailTemplate.Render(content, "http://auth.example.invalid/action"));
        Assert.ThrowsExactly<ArgumentException>(() => PublicAuthEmailCatalog.ForPurpose("unknown"));
        Assert.AreEqual(nameof(IdentityEmail), new IdentityEmail("synthetic@example.invalid", "subject", "private", html).ToString());
    }

    [TestMethod]
    [DataRow("confirmation", "/verify-email#", "E-posta adresini doğrula")]
    [DataRow("password-reset", "/reset-password#", "Parolayı sıfırla")]
    [DataRow("email-change", "/verify-email-change#", "Yeni e-posta adresini doğrula")]
    public async Task Resend_sends_html_and_plain_text_with_the_correct_action_for_every_purpose(string purpose, string path, string label)
    {
        using var handler = new DeliveryHttpHandler();
        var sender = new ResendEmailSender(new DeliveryHttpClientFactory(handler), new("synthetic-key", "sender@example.invalid", "Huzstudio"));
        var delivery = new ResendConfirmationDelivery(sender, new PublicFrontendLinks(new Uri("https://auth.example.invalid")));
        var message = new ConfirmationMessage("recipient@example.invalid", Guid.NewGuid().ToString(), "synthetic-token", DateTimeOffset.UtcNow.AddMinutes(20), purpose);
        await delivery.DeliverAsync(Guid.NewGuid(), message, CancellationToken.None);
        using var body = JsonDocument.Parse(handler.Body!);
        string html = WebUtility.HtmlDecode(body.RootElement.GetProperty("html").GetString()!);
        Assert.IsTrue(html.Contains(label, StringComparison.Ordinal));
        Assert.IsTrue(html.Contains(path, StringComparison.Ordinal));
        string text = body.RootElement.GetProperty("text").GetString()!;
        Assert.IsTrue(text.Contains("https://auth.example.invalid" + path, StringComparison.Ordinal));
        Assert.IsTrue(text.Contains("İşlemi tamamlamak için bu bağlantıyı aç:", StringComparison.Ordinal));
        Assert.IsFalse(text.Contains("Doğrulama kodu:", StringComparison.Ordinal));
        Assert.IsTrue(body.RootElement.GetProperty("subject").GetString()!.Contains(PublicAuthEmailCatalog.ForPurpose(purpose).Subject, StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Existing_manual_delivery_without_a_frontend_origin_keeps_its_plain_text_fallback()
    {
        using var handler = new DeliveryHttpHandler();
        var sender = new ResendEmailSender(new DeliveryHttpClientFactory(handler), new("synthetic-key", "sender@example.invalid", "Huzstudio"));
        var delivery = new ResendConfirmationDelivery(sender, new PublicFrontendLinks(null));
        await delivery.DeliverAsync(Guid.NewGuid(), new("recipient@example.invalid", "synthetic-user", "synthetic-token", DateTimeOffset.UtcNow.AddMinutes(20)), CancellationToken.None);
        using var body = JsonDocument.Parse(handler.Body!);
        Assert.IsFalse(body.RootElement.TryGetProperty("html", out _));
        Assert.IsTrue(body.RootElement.GetProperty("text").GetString()!.Contains("synthetic-token", StringComparison.Ordinal));
    }
}
