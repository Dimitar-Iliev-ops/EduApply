using EduApply.Ranking.BLL.Scoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Ranking.API;
[ApiController,Authorize(Policy="ranking.scores.preview"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class ScorePreviewsController(IScorePreviewService service) : ControllerBase
{
    [HttpPost("internal/v1/score-previews")]
    public ActionResult<ScorePreviewBatchResponse> Preview(ScorePreviewBatchRequest request,CancellationToken ct)=>service.Preview(request,ct);
    [HttpPost("internal/v1/score-formulas/validate")]
    public ActionResult<FormulaValidationResult> Validate(ScoreFormulaDefinition request)=>service.Validate(request);
    [HttpGet("internal/v1/score-strategies")]
    public ActionResult<IReadOnlyList<ScoreStrategyDescriptor>> Strategies()=>Ok(service.Strategies());
}
