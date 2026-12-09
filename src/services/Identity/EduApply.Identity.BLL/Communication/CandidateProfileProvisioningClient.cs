using EduApply.ServiceDefaults;
using System.Net.Http.Json;
namespace EduApply.Identity.BLL.Communication;
public sealed class CandidateProfileProvisioningClient(HttpClient http) : ICandidateProfileProvisioningClient
{
    public async Task<CandidateProfileResponse> ProvisionAsync(string subjectId, ProvisionCandidateProfileRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
        System.ComponentModel.DataAnnotations.Validator.ValidateObject(request, new(request), true);
        using var content = JsonContent.Create(request);
        return await InternalApiTransport.SendAsync<CandidateProfileResponse>(http,
            new HttpRequestMessage(HttpMethod.Put, "internal/v1/candidate-profiles/" + Uri.EscapeDataString(subjectId)) { Content = content }, cancellationToken);
    }
}
