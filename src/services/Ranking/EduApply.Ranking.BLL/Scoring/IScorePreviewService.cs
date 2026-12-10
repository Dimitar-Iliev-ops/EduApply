namespace EduApply.Ranking.BLL.Scoring;
public interface IScorePreviewService
{
    ScorePreviewBatchResponse Preview(ScorePreviewBatchRequest request,CancellationToken ct);
    FormulaValidationResult Validate(ScoreFormulaDefinition request);
    IReadOnlyList<ScoreStrategyDescriptor> Strategies();
}
