namespace EduApply.Ranking.DAL.Execution;
public sealed record RankingRunFilter(int Page,int PageSize,int? CampaignId,int? StageId,string? Status);
