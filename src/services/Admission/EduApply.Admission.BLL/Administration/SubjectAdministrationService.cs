using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Administration;
public sealed class SubjectAdministrationService(SubjectConfigurationStore store, ConfigurationGuard guard) : ISubjectAdministrationService
{
    public async Task<PageResponse<SubjectResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct)
    { guard.Administrator(); return ConfigurationGuard.Page(await store.ListAsync(guard.Query(query,"subjects"),ct),query,ConfigurationResponses.Subject); }
    public async Task<SubjectResponse> GetAsync(int id, CancellationToken ct)
    { guard.Administrator(); return ConfigurationResponses.Subject(ConfigurationGuard.Found(await store.FindAsync(id,ct))); }
    public async Task<SubjectResponse> CreateAsync(CreateSubjectRequest request, CancellationToken ct)
    {
        var value=await guard.WriteAsync("Create","ExamSubject",request,()=>
        { var subject=new ExamSubject(); Apply(subject,request); store.Add(subject); return Task.FromResult(subject); },x=>x.Id,ct);
        return ConfigurationResponses.Subject(value);
    }
    public async Task<SubjectResponse> UpdateAsync(int id, UpdateSubjectRequest request, CancellationToken ct)
    {
        var value=await guard.WriteAsync("Update","ExamSubject",request,async ()=>
        {
            var subject=ConfigurationGuard.Found(await store.FindAsync(id,ct)); ConfigurationGuard.Revision(subject.RowVersion,request.RowVersion);
            var referenced=await store.HasFormulaReferencesAsync(id,ct) || await store.HasEligibilityReferencesAsync(id,ct);
            if (referenced && (subject.Code != ConfigurationGuard.Code(request.Code) || subject.MinimumScore != request.MinimumScore
                || subject.MaximumScore != request.MaximumScore || subject.ResultType.ToString() != request.ResultType))
                throw new ApiFailureException(409,"subject_scale_locked","Referenced input codes/scales/types are immutable. Create a new subject for a new scale.");
            if (!request.IsActive && (await store.HasActiveReferencesAsync(id,ct) || await store.HasEligibilityReferencesAsync(id,ct)))
                throw new ApiFailureException(409,"subject_in_use","Active formulas or retained class eligibility still require this subject.");
            Apply(subject,request); return subject;
        },x=>x.Id,ct);
        return ConfigurationResponses.Subject(value);
    }
    private static void Apply(ExamSubject value, CreateSubjectRequest request)
    {
        ConfigurationGuard.Decimal(request.MinimumScore); ConfigurationGuard.Decimal(request.MaximumScore);
        if (request.MaximumScore <= request.MinimumScore || request.ResultType is not ("ExamScore" or "Grade"))
            throw new ApiFailureException(400,"invalid_subject_range","Maximum score must exceed minimum; resultType must be ExamScore or Grade.");
        value.Code=ConfigurationGuard.Code(request.Code); value.Name=ConfigurationGuard.Name(request.Name); value.MinimumScore=request.MinimumScore;
        value.MaximumScore=request.MaximumScore; value.ResultType=Enum.Parse<ResultType>(request.ResultType); value.IsActive=request.IsActive;
    }
}
