using EduApply.Ranking.BLL.Scoring;
namespace EduApply.Ranking.BLL.RankingInputs;
public sealed record RankingClassInput(int ClassId, string Name, int AvailableCapacity, ScoreFormulaDefinition Formula, ScoreEligibilityDefinition? Eligibility);
