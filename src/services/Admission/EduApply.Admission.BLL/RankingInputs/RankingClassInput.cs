using EduApply.Admission.BLL.Scoring;
namespace EduApply.Admission.BLL.RankingInputs;
public sealed record RankingClassInput(int ClassId, string Name, int AvailableCapacity, ScoreFormulaDefinition Formula, ScoreEligibilityDefinition? Eligibility);
