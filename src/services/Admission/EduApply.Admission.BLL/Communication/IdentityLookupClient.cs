using EduApply.ServiceDefaults;
using System.Net.Http.Json;
namespace EduApply.Admission.BLL.Communication;
public sealed class IdentityLookupClient(HttpClient http) : IIdentityLookupClient
{
    public async Task<IdentityLookupResponse> GetAsync(string subjectId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subjectId);
        return await InternalApiTransport.SendAsync<IdentityLookupResponse>(http,
            new HttpRequestMessage(HttpMethod.Get, "internal/v1/identities/" + Uri.EscapeDataString(subjectId)), cancellationToken);
    }
}
