using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Huzstudio.Platform.Identity.PublicApi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Huzstudio.Platform.Identity.Tests;

[TestClass]
[TestCategory("PostgreSQL")]
public sealed class ProfileLocationIntegrationTests
{
    [TestMethod]
    public async Task RegistrationAndProfileUpdatesRequireAValidCatalogHierarchy()
    {
        await ProfileLocationTestData.SeedAsync();
        string? platformAddress = Environment.GetEnvironmentVariable("PLATFORM_BASE_URL");
        string? publicAddress = Environment.GetEnvironmentVariable("PUBLIC_BASE_URL");
        if (platformAddress is null || publicAddress is null) { Assert.Inconclusive("Run isolated identity verification."); }

        using var catalog = new HttpClient { BaseAddress = new Uri(platformAddress) };
        using var countryOnly = await catalog.PostAsJsonAsync("/locations/v1/selections/validate", new { countryId = ProfileLocationTestData.CountryId });
        Assert.AreEqual(HttpStatusCode.NoContent, countryOnly.StatusCode);
        using var complete = await catalog.PostAsJsonAsync("/locations/v1/selections/validate", new
        {
            countryId = ProfileLocationTestData.CountryId,
            administrativeAreaId = ProfileLocationTestData.AdministrativeAreaId,
            administrativeDistrictId = ProfileLocationTestData.AdministrativeDistrictId
        });
        Assert.AreEqual(HttpStatusCode.NoContent, complete.StatusCode);
        using var wrongParent = await catalog.PostAsJsonAsync("/locations/v1/selections/validate", new
        {
            countryId = ProfileLocationTestData.CountryId,
            administrativeAreaId = ProfileLocationTestData.OtherAdministrativeAreaId
        });
        Assert.AreEqual(HttpStatusCode.BadRequest, wrongParent.StatusCode);

        using var user = new PublicAuthFixture();
        var registration = user.Registration;
        using var rejected = await registration.Client.PostAsJsonAsync("/auth/v1/registrations", new RegisterRequest(
            registration.Email, registration.InitialPassword, "Local", "Tester", CountryId: ProfileLocationTestData.CountryId,
            AdministrativeAreaId: ProfileLocationTestData.OtherAdministrativeAreaId));
        Assert.AreEqual(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.AreEqual(0, registration.Messages().Length, "Invalid location data must not create an account or confirmation message.");

        using var accepted = await registration.Client.PostAsJsonAsync("/auth/v1/registrations", new RegisterRequest(
            registration.Email, registration.InitialPassword, "Local", "Tester", CountryId: ProfileLocationTestData.CountryId,
            AdministrativeAreaId: ProfileLocationTestData.AdministrativeAreaId, AdministrativeDistrictId: ProfileLocationTestData.AdministrativeDistrictId));
        Assert.AreEqual(HttpStatusCode.Accepted, accepted.StatusCode);
        var message = await registration.WaitForMessageAsync();
        using var confirmed = await registration.ConfirmAsync(message);
        Assert.AreEqual(HttpStatusCode.NoContent, confirmed.StatusCode);
        await user.LoginAsync();

        using var profile = await user.Client.GetAsync("/auth/v1/profile");
        Assert.AreEqual(HttpStatusCode.OK, profile.StatusCode);
        JsonElement profileBody = JsonSerializer.Deserialize<JsonElement>(await profile.Content.ReadAsStringAsync());
        Assert.AreEqual(ProfileLocationTestData.CountryId, profileBody.GetProperty("countryId").GetInt64());
        Assert.AreEqual(ProfileLocationTestData.AdministrativeAreaId, profileBody.GetProperty("administrativeAreaId").GetInt64());
        Assert.AreEqual(ProfileLocationTestData.AdministrativeDistrictId, profileBody.GetProperty("administrativeDistrictId").GetInt64());
        Assert.IsFalse(profileBody.GetProperty("legacyLocationNeedsReview").GetBoolean());

        var invalidProfile = new ProfileRequest("Local", "Tester", CountryId: ProfileLocationTestData.CountryId,
            AdministrativeAreaId: ProfileLocationTestData.OtherAdministrativeAreaId);
        user.Client.DefaultRequestHeaders.IfMatch.Add(profile.Headers.ETag!);
        using var invalidUpdate = await user.Client.PutAsJsonAsync("/auth/v1/profile", invalidProfile);
        Assert.AreEqual(HttpStatusCode.BadRequest, invalidUpdate.StatusCode);

        var validProfile = invalidProfile with
        {
            CountryId = ProfileLocationTestData.OtherCountryId,
            AdministrativeAreaId = ProfileLocationTestData.OtherAdministrativeAreaId,
            AdministrativeDistrictId = ProfileLocationTestData.OtherAdministrativeDistrictId
        };
        using var updated = await user.Client.PutAsJsonAsync("/auth/v1/profile", validProfile);
        Assert.AreEqual(HttpStatusCode.NoContent, updated.StatusCode);
        using var afterUpdate = await user.Client.GetAsync("/auth/v1/profile");
        JsonElement updatedBody = JsonSerializer.Deserialize<JsonElement>(await afterUpdate.Content.ReadAsStringAsync());
        Assert.AreEqual(ProfileLocationTestData.OtherCountryId, updatedBody.GetProperty("countryId").GetInt64());
        Assert.AreEqual(ProfileLocationTestData.OtherAdministrativeAreaId, updatedBody.GetProperty("administrativeAreaId").GetInt64());
        Assert.AreEqual(ProfileLocationTestData.OtherAdministrativeDistrictId, updatedBody.GetProperty("administrativeDistrictId").GetInt64());
    }
}
