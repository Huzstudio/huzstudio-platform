using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class PublicProfileTests
{
    [TestMethod]
    public async Task Profile_is_owner_only_requires_csrf_and_uses_etag_for_updates()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync();
        using var read = await fixture.Client.GetAsync("/auth/v1/profile"); Assert.AreEqual(HttpStatusCode.OK, read.StatusCode);
        var body = JsonSerializer.Deserialize<JsonElement>(await read.Content.ReadAsStringAsync()); Assert.AreEqual("Local", body.GetProperty("firstName").GetString());
        var request = new ProfileRequest("Ada", "Lovelace", new DateOnly(1990, 12, 10), PhoneNumber: "+905551234567");
        fixture.Client.DefaultRequestHeaders.Remove("X-CSRF-Token");
        using var csrf = await fixture.Client.PutAsJsonAsync("/auth/v1/profile", request); Assert.AreEqual(HttpStatusCode.BadRequest, csrf.StatusCode);
        await fixture.CsrfAsync();
        using var noVersion = await fixture.Client.PutAsJsonAsync("/auth/v1/profile", request); Assert.AreEqual((HttpStatusCode)428, noVersion.StatusCode);
        fixture.Client.DefaultRequestHeaders.IfMatch.Add(read.Headers.ETag!);
        using var updated = await fixture.Client.PutAsJsonAsync("/auth/v1/profile", request); Assert.AreEqual(HttpStatusCode.NoContent, updated.StatusCode);
        using var stale = await fixture.Client.PutAsJsonAsync("/auth/v1/profile", request); Assert.AreEqual(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        using var current = await fixture.Client.GetAsync("/auth/v1/profile");
        var profile = JsonSerializer.Deserialize<JsonElement>(await current.Content.ReadAsStringAsync());
        Assert.AreEqual("Ada", profile.GetProperty("firstName").GetString()); Assert.IsFalse(profile.GetProperty("phoneNumberConfirmed").GetBoolean());
        using var other = new PublicAuthFixture(); await other.RegisterAsync(); await other.LoginAsync();
        using var isolated = await other.Client.GetAsync("/auth/v1/profile"); var own = JsonSerializer.Deserialize<JsonElement>(await isolated.Content.ReadAsStringAsync());
        Assert.AreNotEqual(profile.GetProperty("userId").GetString(), own.GetProperty("userId").GetString());
        Assert.IsFalse((await isolated.Content.ReadAsStringAsync()).Contains("+905551234567", StringComparison.Ordinal));
    }
    [TestMethod]
    public async Task Photo_rejects_nonimage_and_returns_only_normalized_owner_image()
    {
        using var fixture = new PublicAuthFixture(); await fixture.RegisterAsync(); await fixture.LoginAsync();
        using var read = await fixture.Client.GetAsync("/auth/v1/profile"); fixture.Client.DefaultRequestHeaders.IfMatch.Add(read.Headers.ETag!);
        using var invalid = await fixture.Client.PutAsJsonAsync("/auth/v1/profile/photo", new PhotoRequest(Convert.ToBase64String("<svg>bad</svg>"u8.ToArray())));
        Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var bitmap = new SKBitmap(32, 32); bitmap.Erase(SKColors.Coral);
        using var image = SKImage.FromBitmap(bitmap); using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        using var uploaded = await fixture.Client.PutAsJsonAsync("/auth/v1/profile/photo", new PhotoRequest(Convert.ToBase64String(png.ToArray())));
        Assert.AreEqual(HttpStatusCode.NoContent, uploaded.StatusCode);
        using var photo = await fixture.Client.GetAsync("/auth/v1/profile/photo"); Assert.AreEqual(HttpStatusCode.OK, photo.StatusCode);
        Assert.AreEqual("image/webp", photo.Content.Headers.ContentType?.MediaType);
        using var anonymous = await fixture.Registration.Client.GetAsync("/auth/v1/profile/photo"); Assert.AreEqual(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }
    [TestMethod]
    public async Task Names_and_personal_field_formats_are_validated_on_registration()
    {
        using var fixture = new PublicRegistrationFixture();
        using var missing = await fixture.Client.PostAsJsonAsync("/auth/v1/registrations", new RegisterRequest(fixture.Email, fixture.InitialPassword));
        Assert.AreEqual(HttpStatusCode.BadRequest, missing.StatusCode);
        using var invalid = await fixture.Client.PostAsJsonAsync("/auth/v1/registrations", new RegisterRequest(fixture.Email, fixture.InitialPassword, "Local", "Tester", BirthDate: DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)), PhoneNumber: "555"));
        Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);
    }
}
