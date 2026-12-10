using EduApply.Admission.BLL.Administration;
using EduApply.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController, Authorize(Policy="Administrator")]
[Route("api/admin/subjects")]
[Route("api/v1/admission/admin/subjects")]
public sealed class AdminSubjectsController(ISubjectAdministrationService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageResponse<SubjectResponse>>> List([FromQuery] ConfigurationListRequest query, CancellationToken ct) => await service.ListAsync(query,ct);
    [HttpGet("{id:int}")]
    public async Task<ActionResult<SubjectResponse>> Get(int id, CancellationToken ct) => await service.GetAsync(id,ct);
    [HttpPost]
    public async Task<ActionResult<SubjectResponse>> Create(CreateSubjectRequest request, CancellationToken ct)
    { var result=await service.CreateAsync(request,ct); return CreatedAtAction(nameof(Get),new { id=result.Id },result); }
    [HttpPut("{id:int}")]
    public async Task<ActionResult<SubjectResponse>> Update(int id, UpdateSubjectRequest request, CancellationToken ct) => await service.UpdateAsync(id,request,ct);
}
