using EduApply.Admission.BLL.Administration;
using EduApply.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController, Authorize(Policy="Administrator")]
[Route("api/admin/schools")]
[Route("api/v1/admission/admin/schools")]
public sealed class AdminSchoolsController(ISchoolAdministrationService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageResponse<SchoolResponse>>> List([FromQuery] ConfigurationListRequest query, CancellationToken ct) => await service.ListAsync(query,ct);
    [HttpGet("{id:int}")]
    public async Task<ActionResult<SchoolResponse>> Get(int id, CancellationToken ct) => await service.GetAsync(id,ct);
    [HttpPost]
    public async Task<ActionResult<SchoolResponse>> Create(CreateSchoolRequest request, CancellationToken ct)
    { var result=await service.CreateAsync(request,ct); return CreatedAtAction(nameof(Get),new { id=result.Id },result); }
    [HttpPut("{id:int}")]
    public async Task<ActionResult<SchoolResponse>> Update(int id, UpdateSchoolRequest request, CancellationToken ct) => await service.UpdateAsync(id,request,ct);
}
