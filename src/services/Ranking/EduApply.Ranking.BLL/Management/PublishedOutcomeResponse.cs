using EduApply.Ranking.BLL.Scoring;
using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Ranking.BLL.Management;
public sealed record PublishedOutcomeResponse(Guid RunId,int CampaignId,int StageId,int Version,DateTimeOffset PublishedUtc,
 RankingTiePolicy TiePolicy,RankingResultResponse Result);
