namespace EduApply.Admission.BLL.Scoring;
public interface IScoringPreviews
{
    Task<ScoreCalculationResult> AdminAsync(AdminFormulaPreviewRequest request,CancellationToken ct);
    Task<IReadOnlyList<ScoreStrategyDescriptor>> StrategiesAsync(CancellationToken ct);
    Task<ApplicationScorePreviewResponse> CandidateAsync(int id,int? classId,CancellationToken ct);
    Task<ApplicationScorePreviewResponse> CommissionAsync(int id,int? classId,int? submissionRevision,CancellationToken ct);
}
