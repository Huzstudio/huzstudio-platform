using Huzstudio.Platform.Identity.Hosting;
using System.Net;
using Huzstudio.Platform.Media;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
public sealed class MediaAndDeliveryTests
{
    [TestMethod]
    public void Large_input_is_reencoded_to_bounded_webp_and_invalid_media_is_rejected()
    {
        using var bitmap = new SKBitmap(4096, 4096); bitmap.Erase(SKColors.CadetBlue);
        using var original = SKImage.FromBitmap(bitmap); using var png = original.Encode(SKEncodedImageFormat.Png, 100);
        var output = WebpImageProcessor.Normalize(Convert.ToBase64String(png.ToArray()), ImageProfile.Avatar);
        Assert.IsNotNull(output); Assert.IsTrue(output.Length <= 262144);
        using var codec = SKCodec.Create(new MemoryStream(output));
        Assert.AreEqual(SKEncodedImageFormat.Webp, codec.EncodedFormat); Assert.AreEqual(512, codec.Info.Width); Assert.AreEqual(512, codec.Info.Height);
        Assert.IsNull(WebpImageProcessor.Normalize(Convert.ToBase64String("<svg/>"u8.ToArray()), ImageProfile.Avatar));
        Assert.IsNull(WebpImageProcessor.Normalize("not-base64", ImageProfile.Avatar));
    }
    [TestMethod]
    public void Over_dimension_image_is_rejected_before_decode_and_store_test_mode_is_development_only()
    {
        using var bitmap = new SKBitmap(4097, 1); bitmap.Erase(SKColors.White);
        using var image = SKImage.FromBitmap(bitmap); using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        Assert.IsNull(WebpImageProcessor.Normalize(Convert.ToBase64String(png.ToArray()), ImageProfile.Avatar));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Media:Mode"] = "Test" }).Build();
        Assert.ThrowsExactly<InvalidOperationException>(() => new ServiceCollection().AddPlatformMedia(configuration, development: false));
        Assert.ThrowsExactly<InvalidOperationException>(() => R2StorageOptions.Create(configuration));
    }
    [TestMethod]
    public async Task Resend_uses_fixed_tls_target_stable_outbox_id_and_safe_error()
    {
        using var handler = new DeliveryHttpHandler();
        string secret = Guid.NewGuid().ToString("N"); var options = new ResendEmailOptions(secret, "sender@example.invalid", "Huzstudio");
        var delivery = new ResendConfirmationDelivery(new ResendEmailSender(new DeliveryHttpClientFactory(handler), options), new PublicFrontendLinks(null));
        Guid id = Guid.NewGuid(); var message = new ConfirmationMessage("recipient@example.invalid", "synthetic-user", "synthetic-token", DateTimeOffset.UtcNow.AddMinutes(20));
        await delivery.DeliverAsync(id, message, CancellationToken.None);
        Assert.AreEqual("https://api.resend.com/emails", handler.Target);
        Assert.AreEqual("huzstudio-identity/" + id.ToString("N"), handler.IdempotencyKey);
        Assert.AreEqual("Bearer " + secret, handler.Authorization);
        Assert.IsFalse(options.ToString().Contains(secret, StringComparison.Ordinal));
        handler.Status = HttpStatusCode.TooManyRequests;
        var error = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => delivery.DeliverAsync(id, message, CancellationToken.None));
        Assert.IsFalse(error.Message.Contains("synthetic-provider-response", StringComparison.Ordinal));
    }
    [TestMethod]
    public void Invalid_profile_values_are_rejected_and_dtos_do_not_expose_personal_data()
    {
        Assert.IsFalse(ProfileInput.Valid(new("A", "B", CountryId: 0)));
        Assert.IsFalse(ProfileInput.Valid(new("A", "B", AdministrativeAreaId: 123)));
        Assert.IsFalse(ProfileInput.Valid(new("A", "B", CountryId: 123, AdministrativeDistrictId: 456)));
        Assert.IsFalse(ProfileInput.Valid(new("A", "B", PhoneNumber: "05551234567")));
        Assert.IsFalse(ProfileInput.Valid(new("A\n", "B")));
        Assert.IsTrue(ProfileInput.Valid(new("İpek", "Öztürk", CountryId: 123, AdministrativeAreaId: 456, AdministrativeDistrictId: 789, PhoneNumber: "+905551234567")));
        Assert.AreEqual(nameof(ProfileRequest), new ProfileRequest("Private", "Name").ToString());
    }
    [TestMethod]
    public void Jpeg_orientation_is_applied_before_metadata_is_discarded()
    {
        using var bitmap = new SKBitmap(200, 100); bitmap.Erase(SKColors.Teal);
        using var image = SKImage.FromBitmap(bitmap); using var jpeg = image.Encode(SKEncodedImageFormat.Jpeg, 85);
        byte[] original = jpeg.ToArray();
        byte[] orientation = Convert.FromHexString("FFE1002245786966000049492A0008000000010012010300010000000600000000000000");
        byte[] input = [.. original.Take(2), .. orientation, .. original.Skip(2)];
        var output = WebpImageProcessor.Normalize(Convert.ToBase64String(input), ImageProfile.Avatar); Assert.IsNotNull(output);
        using var decoded = SKCodec.Create(new MemoryStream(output));
        Assert.AreEqual(100, decoded.Info.Width); Assert.AreEqual(200, decoded.Info.Height);
        Assert.AreEqual(SKEncodedOrigin.TopLeft, decoded.EncodedOrigin);
    }

}
