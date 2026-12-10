namespace EduApply.Admission.BLL.Scoring;
public interface IScoreCalculationClient
{
    Task<ScorePreviewBatchResponse> PreviewAsync(ScorePreviewBatchRequest request,CancellationToken ct);
    Task<FormulaValidationResult> ValidateAsync(ScoreFormulaDefinition request,CancellationToken ct);
    Task<IReadOnlyList<ScoreStrategyDescriptor>> StrategiesAsync(CancellationToken ct);
}
