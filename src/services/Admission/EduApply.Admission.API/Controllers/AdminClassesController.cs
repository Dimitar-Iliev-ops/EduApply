using EduApply.Admission.BLL.Administration;
using EduApply.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController, Authorize(Policy="Administrator")]
[Route("api/admin/classes")]
[Route("api/v1/admission/admin/classes")]
public sealed class AdminClassesController(IClassAdministrationService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageResponse<ClassResponse>>> List([FromQuery] ConfigurationListRequest query, CancellationToken ct) => await service.ListAsync(query,ct);
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClassResponse>> Get(int id, CancellationToken ct) => await service.GetAsync(id,ct);
    [HttpPost]
    public async Task<ActionResult<ClassResponse>> Create(CreateClassRequest request, CancellationToken ct)
    { var result=await service.CreateAsync(request,ct); return CreatedAtAction(nameof(Get),new { id=result.Id },result); }
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ClassResponse>> Update(int id, UpdateClassRequest request, CancellationToken ct) => await service.UpdateAsync(id,request,ct);
}
