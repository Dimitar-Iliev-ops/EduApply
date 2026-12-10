using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Administration;
public sealed class ClassAdministrationService(ClassConfigurationStore store, CampaignConfigurationStore campaigns, SchoolConfigurationStore schools,
    ProgramConfigurationStore programs, FormulaConfigurationStore formulas, SubjectConfigurationStore subjects, ConfigurationGuard guard) : IClassAdministrationService
{
    public async Task<PageResponse<ClassResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct)
    { guard.Administrator(); return ConfigurationGuard.Page(await store.ListAsync(guard.Query(query,"classes"),ct),query,ConfigurationResponses.Class); }
    public async Task<ClassResponse> GetAsync(int id, CancellationToken ct)
    { guard.Administrator(); return ConfigurationResponses.Class(ConfigurationGuard.Found(await store.FindAsync(id,ct))); }
    public async Task<ClassResponse> CreateAsync(CreateClassRequest request, CancellationToken ct)
    {
        var value=await guard.WriteAsync("Create","SchoolClass",request,async () =>
        { var schoolClass=new SchoolClass(); await ApplyAsync(schoolClass,request,ct); store.Add(schoolClass); return schoolClass; },x=>x.Id,ct);
        return ConfigurationResponses.Class(value);
    }
    public async Task<ClassResponse> UpdateAsync(int id, UpdateClassRequest request, CancellationToken ct)
    {
        var value=await guard.WriteAsync("Update","SchoolClass",request,async () =>
        {
            var schoolClass=ConfigurationGuard.Found(await store.FindAsync(id,ct)); ConfigurationGuard.Revision(schoolClass.RowVersion,request.RowVersion);
            ConfigurationGuard.Draft(ConfigurationGuard.Found(await campaigns.FindAsync(schoolClass.CampaignId,ct)));
            await ApplyAsync(schoolClass,request,ct); return schoolClass;
        },x=>x.Id,ct);
        return ConfigurationResponses.Class(value);
    }
    private async Task ApplyAsync(SchoolClass value, CreateClassRequest request, CancellationToken ct)
    {
        ConfigurationGuard.Draft(ConfigurationGuard.Found(await campaigns.FindAsync(request.CampaignId,ct)));
        var school=ConfigurationGuard.Found(await schools.FindAsync(request.SchoolId,ct));
        var program=ConfigurationGuard.Found(await programs.FindAsync(request.ProgramId,ct));
        var formula=ConfigurationGuard.Found(await formulas.FindAsync(request.ScoreFormulaId,ct));
        if (program.SchoolId != school.Id) throw new ApiFailureException(400,"program_school_mismatch","The program must belong to the selected school.");
        if (request.IsActive && (!school.IsActive || !program.IsActive || !formula.IsActive || formula.Components.Any(c=>!c.Subject.IsActive)))
            throw new ApiFailureException(400,"inactive_configuration","An active class requires active school, program, formula and subjects.");
        if (request.EligibilitySubjectId.HasValue != request.MinimumEligibilityScore.HasValue)
            throw new ApiFailureException(400,"invalid_eligibility","Provide both eligibility subject and minimum score, or neither.");
        if (request.EligibilitySubjectId is { } subjectId)
        {
            var subject=ConfigurationGuard.Found(await subjects.FindAsync(subjectId,ct)); var minimum=request.MinimumEligibilityScore!.Value; ConfigurationGuard.Decimal(minimum);
            if ((request.IsActive && !subject.IsActive) || minimum < subject.MinimumScore || minimum > subject.MaximumScore)
                throw new ApiFailureException(400,"invalid_eligibility","Eligibility threshold must be within its configured subject scale and active when the class is active.");
        }
        value.CampaignId=request.CampaignId; value.SchoolId=school.Id; value.ProgramId=program.Id; value.ScoreFormulaId=formula.Id;
        value.Code=ConfigurationGuard.Code(request.Code); value.Name=ConfigurationGuard.Name(request.Name); value.Description=request.Description?.Trim() ?? "";
        value.Capacity=request.Capacity; value.IsActive=request.IsActive; value.EligibilitySubjectId=request.EligibilitySubjectId; value.MinimumEligibilityScore=request.MinimumEligibilityScore;
    }
}
