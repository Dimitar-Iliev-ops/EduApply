using EduApply.Ranking.BLL.Scoring;
namespace EduApply.Ranking.BLL.RankingInputs;
public sealed record RankingPreferenceInput(int ClassId, int Position, int FormulaId, int FormulaVersion);
