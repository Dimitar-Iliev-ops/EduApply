using EduApply.Admission.BLL.Catalog;
using EduApply.ServiceDefaults;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Admission.API.Controllers;
[ApiController, Route("api/v1/admission")]
public sealed class PublicAdmissionCatalogController(IPublicAdmissionCatalog catalog) : ControllerBase
{
    [HttpGet("campaigns")]
    public async Task<ActionResult<PageResponse<PublicCampaignResponse>>> ListCampaigns([FromQuery] PublicCatalogQuery query,CancellationToken ct) => await catalog.ListCampaignsAsync(query,ct);
    [HttpGet("campaigns/{id:int}")]
    public async Task<ActionResult<PublicCampaignResponse>> GetCampaign(int id,CancellationToken ct) => await catalog.GetCampaignAsync(id,ct);
    [HttpGet("schools")]
    public async Task<ActionResult<PageResponse<PublicSchoolResponse>>> ListSchools([FromQuery] PublicCatalogQuery query,CancellationToken ct) => await catalog.ListSchoolsAsync(query,ct);
    [HttpGet("schools/{id:int}")]
    public async Task<ActionResult<PublicSchoolResponse>> GetSchool(int id,CancellationToken ct) => await catalog.GetSchoolAsync(id,ct);
    [HttpGet("programs")]
    public async Task<ActionResult<PageResponse<PublicProgramResponse>>> ListPrograms([FromQuery] PublicCatalogQuery query,CancellationToken ct) => await catalog.ListProgramsAsync(query,ct);
    [HttpGet("programs/{id:int}")]
    public async Task<ActionResult<PublicProgramResponse>> GetProgram(int id,CancellationToken ct) => await catalog.GetProgramAsync(id,ct);
    [HttpGet("classes")]
    public async Task<ActionResult<PageResponse<PublicClassResponse>>> ListClasses([FromQuery] PublicCatalogQuery query,CancellationToken ct) => await catalog.ListClassesAsync(query,ct);
    [HttpGet("classes/{id:int}")]
    public async Task<ActionResult<PublicClassResponse>> GetClass(int id,CancellationToken ct) => await catalog.GetClassAsync(id,ct);
    [HttpGet("formulas")]
    public async Task<ActionResult<PageResponse<PublicFormulaResponse>>> ListFormulas([FromQuery] PublicCatalogQuery query,CancellationToken ct) => await catalog.ListFormulasAsync(query,ct);
    [HttpGet("formulas/{id:int}")]
    public async Task<ActionResult<PublicFormulaResponse>> GetFormula(int id,CancellationToken ct) => await catalog.GetFormulaAsync(id,ct);
    [HttpGet("subjects")]
    public async Task<ActionResult<PageResponse<PublicSubjectResponse>>> ListSubjects([FromQuery] PublicCatalogQuery query,CancellationToken ct) => await catalog.ListSubjectsAsync(query,ct);
    [HttpGet("subjects/{id:int}")]
    public async Task<ActionResult<PublicSubjectResponse>> GetSubject(int id,CancellationToken ct) => await catalog.GetSubjectAsync(id,ct);
}
