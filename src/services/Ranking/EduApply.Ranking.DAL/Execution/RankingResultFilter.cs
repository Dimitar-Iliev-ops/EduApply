namespace EduApply.Ranking.DAL.Execution;
public sealed record RankingResultFilter(int Page,int PageSize,int? ClassId,bool? Assigned,long? RegistrationNumber,int? PreferencePosition,decimal? MinimumAssignedScore, int[]? ClassIds = null);
