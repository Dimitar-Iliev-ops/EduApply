using EduApply.Admission.BLL.Administration;
using EduApply.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController, Authorize(Policy="Administrator")]
[Route("api/admin/campaigns")]
[Route("api/v1/admission/admin/campaigns")]
public sealed class AdminCampaignsController(ICampaignAdministrationService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PageResponse<CampaignResponse>>> List([FromQuery] ConfigurationListRequest query, CancellationToken ct) => await service.ListAsync(query,ct);
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CampaignResponse>> Get(int id, CancellationToken ct) => await service.GetAsync(id,ct);
    [HttpPost]
    public async Task<ActionResult<CampaignResponse>> Create(CreateCampaignRequest request, CancellationToken ct)
    { var result=await service.CreateAsync(request,ct); return CreatedAtAction(nameof(Get),new { id=result.Id },result); }
    [HttpPut("{id:int}")]
    public async Task<ActionResult<CampaignResponse>> Update(int id, UpdateCampaignRequest request, CancellationToken ct) => await service.UpdateAsync(id,request,ct);
    [HttpPost("{id:int}/activate") ]
    public async Task<ActionResult<CampaignResponse>> Activate(int id, ConfigurationRevisionRequest request, CancellationToken ct) => await service.ActivateAsync(id,request,ct);
    [HttpPost("{id:int}/archive") ]
    public async Task<ActionResult<CampaignResponse>> Archive(int id, ConfigurationRevisionRequest request, CancellationToken ct) => await service.ArchiveAsync(id,request,ct);
}
