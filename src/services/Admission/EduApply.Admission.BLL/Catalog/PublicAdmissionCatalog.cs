using EduApply.Admission.BLL.Administration;
using EduApply.Admission.DAL;
using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
using Microsoft.Extensions.Options;
namespace EduApply.Admission.BLL.Catalog;
public sealed class PublicAdmissionCatalog(PublicCatalogStore store, StageSchedule schedule, IOptions<AdmissionDatabaseOptions> database) : IPublicAdmissionCatalog
{
    private void RequireStorage()
    {
        if (string.IsNullOrWhiteSpace(database.Value.ConnectionString))
            throw new ApiFailureException(503,"catalog_unavailable","The operational catalog database is not configured. Demo data remains on its explicit compatibility route.");
    }
    private ConfigurationQuery Query(PublicCatalogQuery query, bool codeSort)
    {
        RequireStorage(); ConfigurationGuard.Validate(query);
        if (query.SortBy is not ("id" or "name") && !(codeSort && query.SortBy=="code"))
            throw new ApiFailureException(400,"invalid_sort","Unsupported catalog sort field.");
        return new(query.Page,query.PageSize,string.IsNullOrWhiteSpace(query.Search)?null:query.Search.Trim(),query.SortBy,query.Descending,CampaignId:query.CampaignId,SchoolId:query.SchoolId);
    }
    public async Task<PageResponse<PublicCampaignResponse>> ListCampaignsAsync(PublicCatalogQuery query,CancellationToken ct)
    {
        var page=await store.ListCampaignsAsync(Query(query,false),ct);
        return new(page.Items.Select(Map).ToArray(),query.Page,query.PageSize,page.Total);
    }
    public async Task<PublicCampaignResponse> GetCampaignAsync(int id,CancellationToken ct)
    { RequireStorage(); return Map(ConfigurationGuard.Found(await store.CampaignAsync(id,ct))); }
    public async Task<PageResponse<PublicSchoolResponse>> ListSchoolsAsync(PublicCatalogQuery query,CancellationToken ct)
    {
        var page=await store.ListSchoolsAsync(Query(query,true),ct);
        return new(page.Items.Select(Map).ToArray(),query.Page,query.PageSize,page.Total);
    }
    public async Task<PublicSchoolResponse> GetSchoolAsync(int id,CancellationToken ct)
    { RequireStorage(); return Map(ConfigurationGuard.Found(await store.SchoolAsync(id,ct))); }
    public async Task<PageResponse<PublicProgramResponse>> ListProgramsAsync(PublicCatalogQuery query,CancellationToken ct)
    {
        var page=await store.ListProgramsAsync(Query(query,true),ct);
        return new(page.Items.Select(Map).ToArray(),query.Page,query.PageSize,page.Total);
    }
    public async Task<PublicProgramResponse> GetProgramAsync(int id,CancellationToken ct)
    { RequireStorage(); return Map(ConfigurationGuard.Found(await store.ProgramAsync(id,ct))); }
    public async Task<PageResponse<PublicClassResponse>> ListClassesAsync(PublicCatalogQuery query,CancellationToken ct)
    {
        var page=await store.ListClassesAsync(Query(query,true),ct);
        return new(page.Items.Select(Map).ToArray(),query.Page,query.PageSize,page.Total);
    }
    public async Task<PublicClassResponse> GetClassAsync(int id,CancellationToken ct)
    { RequireStorage(); return Map(ConfigurationGuard.Found(await store.ClassAsync(id,ct))); }
    public async Task<PageResponse<PublicFormulaResponse>> ListFormulasAsync(PublicCatalogQuery query,CancellationToken ct)
    {
        var page=await store.ListFormulasAsync(Query(query,false),ct);
        return new(page.Items.Select(Map).ToArray(),query.Page,query.PageSize,page.Total);
    }
    public async Task<PublicFormulaResponse> GetFormulaAsync(int id,CancellationToken ct)
    { RequireStorage(); return Map(ConfigurationGuard.Found(await store.FormulaAsync(id,ct))); }
    public async Task<PageResponse<PublicSubjectResponse>> ListSubjectsAsync(PublicCatalogQuery query,CancellationToken ct)
    {
        var page=await store.ListSubjectsAsync(Query(query,true),ct);
        return new(page.Items.Select(Map).ToArray(),query.Page,query.PageSize,page.Total);
    }
    public async Task<PublicSubjectResponse> GetSubjectAsync(int id,CancellationToken ct)
    { RequireStorage(); return Map(ConfigurationGuard.Found(await store.SubjectAsync(id,ct))); }

    private PublicCampaignResponse Map(AdmissionCampaign x) => new(x.Id,x.Name,$"{x.AcademicYearStart}/{x.AcademicYearStart+1}",x.AdmissionInformation,
        x.Stages.OrderBy(s=>s.Sequence).Select(s=>new PublicStageResponse(s.Id,s.Name,s.Sequence,s.ApplicationsOpenUtc,s.ApplicationsCloseUtc,s.ReviewOpenUtc,s.CorrectionDeadlineUtc,s.ReviewCloseUtc,s.RankingAvailableUtc,s.PublicationNotBeforeUtc,schedule.Window(s))).ToArray());
    private static PublicSchoolResponse Map(School x) => new(x.Id,x.Code,x.Name,x.City,x.Description);
    private static PublicProgramResponse Map(EducationalProgram x) => new(x.Id,x.SchoolId,x.Code,x.Name,x.Description,x.Specialty,x.StudyProfile);
    private static PublicClassResponse Map(SchoolClass x) => new(x.Id,x.CampaignId,x.SchoolId,x.School.Name,x.ProgramId,x.Program.Name,x.Code,x.Name,x.Description,x.Capacity,x.EligibilitySubjectId,x.MinimumEligibilityScore,Map(x.ScoreFormula));
    private static PublicSubjectResponse Map(ExamSubject x) => new(x.Id,x.Code,x.Name,x.MinimumScore,x.MaximumScore,x.ResultType.ToString());
    private static PublicFormulaResponse Map(ScoreFormula x) => new(x.Id,x.DefinitionId,x.Version,x.Name,x.Description,x.StrategyKey,x.MaximumScore,x.DecimalPlaces,x.RoundingMode,x.Components.OrderBy(c=>c.Sequence).Select(ConfigurationResponses.Component).ToArray(),x.StrategyVersion,x.PolicyVersion,x.EntranceSubjectId,x.MinimumEntranceScore);
}
