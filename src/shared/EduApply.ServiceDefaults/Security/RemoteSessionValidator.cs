using System.Net.Http.Json;
namespace EduApply.ServiceDefaults.Security;
public sealed class RemoteSessionValidator(HttpClient http) : IAccessSessionValidator
{
    public async Task<bool> IsValidAsync(string subject, int version, Guid sessionId, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync($"internal/v1/session-status/{Uri.EscapeDataString(subject)}/{version}/{sessionId:D}", cancellationToken);
            return response.IsSuccessStatusCode && (await response.Content.ReadFromJsonAsync<SessionStatusResponse>(cancellationToken))?.Active == true;
        }
        catch (HttpRequestException) { return false; }
        catch (OperationCanceledException) { return false; }
    }
}
