namespace EduApply.Ranking.BLL.Execution;
public sealed record RankingEvaluation(IReadOnlyList<RankedPreference> Scores, IReadOnlyList<RankingOutcome> Outcomes,
 long ProposalCount, long DisplacementCount);
