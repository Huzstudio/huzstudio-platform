using System.Net;
using System.Net.Http.Json;

namespace Huzstudio.Platform.Identity.PublicApi;

internal sealed class PlatformLocationSelectionValidator(HttpClient client)
{
    internal async Task<bool?> ValidateAsync(ProfileRequest profile, CancellationToken cancellationToken)
    {
        if (profile.CountryId is null && profile.AdministrativeAreaId is null && profile.AdministrativeDistrictId is null) { return true; }
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "locations/v1/selections/validate")
            { Content = JsonContent.Create(new LocationSelectionValidationRequest(profile.CountryId, profile.AdministrativeAreaId, profile.AdministrativeDistrictId)) };
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            return response.StatusCode switch
            {
                HttpStatusCode.NoContent => true,
                HttpStatusCode.BadRequest => false,
                _ => null
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (HttpRequestException) { return null; }
        catch (TaskCanceledException) { return null; }
    }
}
