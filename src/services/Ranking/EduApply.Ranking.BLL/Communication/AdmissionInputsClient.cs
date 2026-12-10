using EduApply.ServiceDefaults;
using System.Net.Http.Json;
namespace EduApply.Ranking.BLL.Communication;
public sealed class AdmissionInputsClient(HttpClient http) : IAdmissionInputsClient
{
    public async Task<SnapshotDescriptor> CreateSnapshotAsync(SnapshotCreationRequest request, Guid requestId, CancellationToken cancellationToken = default)
    {
        if (requestId == Guid.Empty) throw new ArgumentException("A stable request ID is required.", nameof(requestId));
        System.ComponentModel.DataAnnotations.Validator.ValidateObject(request, new(request), true);
        var message = new HttpRequestMessage(HttpMethod.Post, "internal/v1/ranking-inputs") { Content = JsonContent.Create(request) };
        message.Headers.Add("Idempotency-Key", requestId.ToString("D"));
        return await InternalApiTransport.SendAsync<SnapshotDescriptor>(http, message, cancellationToken);
    }
    public async Task<AdmissionDataResponse> GetAdmissionDataAsync(Guid snapshotId, CancellationToken cancellationToken = default)
    {
        if (snapshotId == Guid.Empty) throw new ArgumentException("A snapshot ID is required.", nameof(snapshotId));
        return await InternalApiTransport.SendAsync<AdmissionDataResponse>(http,
            new HttpRequestMessage(HttpMethod.Get, $"internal/v1/ranking-inputs/{snapshotId:D}/applications"), cancellationToken);
    }
    public async Task<IReadOnlyList<FormulaConfigurationResponse>> GetFormulasAsync(Guid snapshotId, CancellationToken cancellationToken = default)
    {
        if (snapshotId == Guid.Empty) throw new ArgumentException("A snapshot ID is required.", nameof(snapshotId));
        return await InternalApiTransport.SendAsync<IReadOnlyList<FormulaConfigurationResponse>>(http,
            new HttpRequestMessage(HttpMethod.Get, $"internal/v1/ranking-inputs/{snapshotId:D}/formulas"), cancellationToken);
    }
}
