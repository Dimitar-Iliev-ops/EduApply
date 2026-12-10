using EduApply.Ranking.BLL.Scoring;
using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Ranking.BLL.Management;
public sealed record RankingRunResponse(Guid Id,int CampaignId,int StageId,int Version,string Status,string AdministratorId,
 DateTimeOffset CreatedUtc,DateTimeOffset? StartedUtc,DateTimeOffset? CompletedUtc,DateTimeOffset? PublishedUtc,string? PublishedBy,string? FailureCode,string RowVersion);
