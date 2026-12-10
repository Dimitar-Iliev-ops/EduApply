using EduApply.ServiceDefaults;
using System.Net.Http.Json;
namespace EduApply.Admission.BLL.Communication;
public sealed class RankingResultsClient(HttpClient http) : IRankingResultsClient
{
    public async Task<PublishedRankingResultResponse> GetPublishedAsync(Guid resultId, CancellationToken cancellationToken = default)
    {
        if (resultId == Guid.Empty) throw new ArgumentException("A result ID is required.", nameof(resultId));
        return await InternalApiTransport.SendAsync<PublishedRankingResultResponse>(http,
            new HttpRequestMessage(HttpMethod.Get, $"internal/v1/published-results/{resultId:D}"), cancellationToken);
    }
    public async Task<ScorePreviewResponse> PreviewAsync(ScorePreviewRequest request, CancellationToken cancellationToken = default)
    {
        System.ComponentModel.DataAnnotations.Validator.ValidateObject(request, new(request), true);
        return await InternalApiTransport.SendAsync<ScorePreviewResponse>(http,
            new HttpRequestMessage(HttpMethod.Post, "internal/v1/score-previews") { Content = JsonContent.Create(request) }, cancellationToken);
    }
}
