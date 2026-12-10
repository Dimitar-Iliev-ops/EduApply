using EduApply.ServiceDefaults.Security;
namespace EduApply.Ranking.BLL.Scoring;
public sealed class ScorePreviewService(IRequestActor actor,IScoreCalculationService calculator,IScoreStrategyResolver resolver) : IScorePreviewService
{
    public ScorePreviewBatchResponse Preview(ScorePreviewBatchRequest request,CancellationToken ct)
    {
        actor.RequireScope("ranking.scores.preview");
        if(request.Items is null||request.Items.Count is <1 or >100||request.Items.Any(x=>x is null)) throw new ApiFailureException(400,"invalid_preview_batch","Provide 1–100 nonnull calculation requests.");
        return new(request.Items.Select(x=>calculator.Calculate(x,ct)).ToArray());
    }
    public FormulaValidationResult Validate(ScoreFormulaDefinition request) {actor.RequireScope("ranking.scores.preview");return calculator.Validate(request);}
    public IReadOnlyList<ScoreStrategyDescriptor> Strategies() {actor.RequireScope("ranking.scores.preview");return resolver.Strategies;}
}
