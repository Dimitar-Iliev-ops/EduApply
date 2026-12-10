namespace EduApply.Ranking.BLL.Execution;
public sealed record RankingOutcome(int ApplicationId, int? ClassId, int? PreferencePosition, string Reason);
