using EduApply.Admission.BLL.Candidates;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController,Authorize(Policy="Candidate"),Route("api/candidates/me"),Route("api/v1/admission/candidates/me")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class CandidatesController(ICandidateProfileManagement service) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<CandidateProfileResponse>> Get(CancellationToken ct)=>await service.GetAsync(ct);
    [HttpPut] public async Task<ActionResult<CandidateProfileResponse>> Update(UpdateCandidateProfileRequest request,CancellationToken ct)=>await service.UpdateAsync(request,ct);
}
