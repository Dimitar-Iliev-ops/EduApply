using EduApply.Admission.BLL;
using EduApply.ServiceDefaults;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController]
public sealed class CampaignsController(ICampaignCatalogService catalog) : ControllerBase
{
    [HttpGet("/api/catalog/campaigns")]
    public async Task<ActionResult<IReadOnlyList<CampaignSummary>>> LegacyList(CancellationToken cancellationToken) =>
        Ok(await catalog.ListAsync(cancellationToken));

}
