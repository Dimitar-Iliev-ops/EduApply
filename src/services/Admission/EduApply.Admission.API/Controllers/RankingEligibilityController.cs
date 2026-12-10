using EduApply.Admission.BLL.Reviews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController,Authorize(Policy="admission.eligibility.read"),Route("internal/v1/ranking-eligibility")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class RankingEligibilityController(IRankingEligibility service) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<RankingEligibilityResponse>> Get([FromQuery] RankingEligibilityRequest query,CancellationToken ct)=>await service.GetAsync(query,ct);
}
