using EduApply.Ranking.BLL.RankingInputs;
using EduApply.ServiceDefaults;
namespace EduApply.Ranking.BLL.Management;
public interface IRankingManagement
{
 Task<RankingValidationResponse> ValidateAsync(RankingRequest request,CancellationToken ct);
 Task<RankingRunResponse> ExecuteAsync(RankingRequest request,CancellationToken ct);
 Task<PageResponse<RankingRunResponse>> ListAsync(RankingQuery query,CancellationToken ct);
 Task<RankingDetailsResponse> DetailsAsync(Guid id,CancellationToken ct);
 Task<PageResponse<RankingResultResponse>> ResultsAsync(Guid id,RankingResultsQuery query,CancellationToken ct);
 Task<IReadOnlyList<RankingClassResponse>> ClassesAsync(Guid id,CancellationToken ct);
 Task<RankingStatisticsResponse> StatisticsAsync(Guid id,CancellationToken ct);
 Task<RankingRunResponse> PublishAsync(Guid id,PublishRankingRequest request,CancellationToken ct);
 Task<PageResponse<PublishedOutcomeResponse>> MineAsync(RankingQuery query,CancellationToken ct);
}
