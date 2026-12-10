namespace EduApply.Ranking.BLL.Scoring;
public sealed record ScoreStrategyEvaluation(decimal UnroundedTotal,IReadOnlyList<ScoreComponentBreakdown> Components,IReadOnlyList<ScoreIssue> EligibilityIssues);
