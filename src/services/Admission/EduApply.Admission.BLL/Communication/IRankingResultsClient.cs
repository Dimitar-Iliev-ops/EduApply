namespace EduApply.Admission.BLL.Communication;
public interface IRankingResultsClient
{
    Task<PublishedRankingResultResponse> GetPublishedAsync(Guid resultId, CancellationToken cancellationToken = default);
    Task<ScorePreviewResponse> PreviewAsync(ScorePreviewRequest request, CancellationToken cancellationToken = default);
}
