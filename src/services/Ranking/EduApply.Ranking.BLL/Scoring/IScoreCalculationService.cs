namespace EduApply.Ranking.BLL.Scoring;
public interface IScoreCalculationService
{
    FormulaValidationResult Validate(ScoreFormulaDefinition formula);
    ScoreCalculationResult Calculate(ScoreCalculationRequest request,CancellationToken ct=default);
}
