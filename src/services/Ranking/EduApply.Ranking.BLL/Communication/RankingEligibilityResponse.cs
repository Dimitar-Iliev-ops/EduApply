namespace EduApply.Ranking.BLL.Communication;
public sealed record RankingEligibilityResponse(int CampaignId,int StageId,DateTimeOffset ObservedUtc,int Page,int PageSize,long TotalCount,IReadOnlyList<EligibleApplicationInput> Items,bool IsSnapshot);
