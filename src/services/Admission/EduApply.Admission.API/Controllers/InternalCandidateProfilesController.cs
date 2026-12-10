using EduApply.Admission.BLL.Profiles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController, Route("internal/v1/candidate-profiles"), Authorize(Policy = "admission.profiles.provision")]
public sealed class InternalCandidateProfilesController(ICandidateProfileService service) : ControllerBase
{
    [HttpPut("{subjectId}")]
    public async Task<ActionResult<CandidateProfileResponse>> Provision(string subjectId, ProvisionCandidateProfileRequest request, CancellationToken ct) =>
        await service.ProvisionAsync(subjectId, request, ct);
}
