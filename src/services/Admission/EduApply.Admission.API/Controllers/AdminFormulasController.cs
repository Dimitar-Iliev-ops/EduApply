using EduApply.Admission.BLL.Administration;
using EduApply.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController, Authorize(Policy="Administrator")]
[Route("api/admin/formulas")]
[Route("api/v1/admission/admin/formulas")]
public sealed class AdminFormulasController(IFormulaAdministrationService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageResponse<FormulaResponse>>> List([FromQuery] ConfigurationListRequest query, CancellationToken ct) => await service.ListAsync(query,ct);
    [HttpGet("{id:int}")]
    public async Task<ActionResult<FormulaResponse>> Get(int id, CancellationToken ct) => await service.GetAsync(id,ct);
    [HttpPost]
    public async Task<ActionResult<FormulaResponse>> Create(CreateFormulaRequest request, CancellationToken ct)
    { var result=await service.CreateAsync(request,ct); return CreatedAtAction(nameof(Get),new { id=result.Id },result); }
    [HttpPut("{id:int}")]
    public async Task<ActionResult<FormulaResponse>> Update(int id, UpdateFormulaRequest request, CancellationToken ct) => await service.UpdateAsync(id,request,ct);
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<FormulaResponse>> SetStatus(int id, FormulaStatusRequest request, CancellationToken ct) => await service.SetStatusAsync(id,request,ct);
}
