using EduApply.Admission.BLL.Scoring;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class ScorePreviewsController(IScoringPreviews previews) : ControllerBase
{
    [Authorize(Policy="Administrator"),HttpPost("api/admin/formulas/preview"),HttpPost("api/v1/admission/admin/formulas/preview")]
    public async Task<ActionResult<ScoreCalculationResult>> Admin(AdminFormulaPreviewRequest request,CancellationToken ct)=>await previews.AdminAsync(request,ct);
    [Authorize(Policy="Administrator"),HttpGet("api/admin/formulas/strategies"),HttpGet("api/v1/admission/admin/formulas/strategies")]
    public async Task<ActionResult<IReadOnlyList<ScoreStrategyDescriptor>>> Strategies(CancellationToken ct)=>Ok(await previews.StrategiesAsync(ct));
    [Authorize(Policy="Candidate"),HttpGet("api/applications/{id:int}/score-preview"),HttpGet("api/v1/admission/applications/{id:int}/score-preview")]
    public async Task<ActionResult<ApplicationScorePreviewResponse>> Candidate(int id,CancellationToken ct,int? classId=null)=>await previews.CandidateAsync(id,classId,ct);
    [Authorize(Policy="CommissionMember"),HttpGet("api/commission/applications/{id:int}/score-preview"),HttpGet("api/v1/admission/commission/applications/{id:int}/score-preview")]
    public async Task<ActionResult<ApplicationScorePreviewResponse>> Commission(int id,CancellationToken ct,int? classId=null,int? submissionRevision=null)=>await previews.CommissionAsync(id,classId,submissionRevision,ct);
}
