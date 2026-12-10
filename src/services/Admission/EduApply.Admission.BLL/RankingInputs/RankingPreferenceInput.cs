using EduApply.Admission.BLL.Scoring;
namespace EduApply.Admission.BLL.RankingInputs;
public sealed record RankingPreferenceInput(int ClassId, int Position, int FormulaId, int FormulaVersion);
