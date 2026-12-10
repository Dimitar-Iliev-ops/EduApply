using EduApply.Admission.BLL.Administration;
using EduApply.Admission.BLL.Candidates;
using EduApply.Admission.BLL.Reviews;
using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Scoring;
public sealed class ScoringPreviews(IScoreCalculationClient client,FormulaDefinitionBuilder builder,CandidateAccess candidates,CandidateApplicationStore store,ReviewAccess reviewers,ConfigurationUnitOfWork unit,IRequestActor actor) : IScoringPreviews
{
    public async Task<ScoreCalculationResult> AdminAsync(AdminFormulaPreviewRequest request,CancellationToken ct)
    {
        actor.RequireRole("Administrator");ConfigurationGuard.Validate(request);
        var formula=new ScoreFormula {Version=request.Version};await builder.PopulateAsync(formula,request.Formula,false,ct);
        if(request.Results.Any(x=>x is null)) throw new ApiFailureException(400,"invalid_results","Score inputs cannot be null.");
        var batch=new ScorePreviewBatchRequest {Items=[new(ScoreFormulaMapper.Definition(formula,false),new CandidateScoreContext {Results=request.Results.Select(x=>new ScoreInput(x.SubjectId,x.Score)).ToArray()})]};
        return (await client.PreviewAsync(batch,ct)).Results.Single();
    }
    public Task<IReadOnlyList<ScoreStrategyDescriptor>> StrategiesAsync(CancellationToken ct) {actor.RequireRole("Administrator");return client.StrategiesAsync(ct);}
    public async Task<ApplicationScorePreviewResponse> CandidateAsync(int id,int? classId,CancellationToken ct)
    {
        _=candidates.Subject;ValidateClass(classId);
        var prepared=await Read(async ()=>{
            var app=await candidates.OwnedAsync(id,ct);
            if(app.Status is ApplicationStatus.Submitted or ApplicationStatus.UnderReview or ApplicationStatus.Approved)
            {
                var saved=SubmissionEvidence.Read(app);return await Prepare(app,saved.Payload.Preferences,saved.Payload.ExamResults,"Submitted",saved.Revision,classId,ct);
            }
            return await Prepare(app,app.Preferences.OrderBy(x=>x.Position).Select(CandidateResponses.Preference).ToArray(),app.ExamResults.Select(CandidateResponses.Result).ToArray(),
                app.Status==ApplicationStatus.Draft?"CurrentDraft":"CurrentCorrection",null,classId,ct);
        },ct);
        return await Calculate(prepared,ct);
    }
    public async Task<ApplicationScorePreviewResponse> CommissionAsync(int id,int? classId,int? submissionRevision,CancellationToken ct)
    {
        _=reviewers.Reviewer;ValidateClass(classId);
        if(submissionRevision is <=0) throw new ApiFailureException(400,"invalid_submission_revision","Use a positive submitted revision.");
        var prepared=await Read(async ()=>{var app=await reviewers.FindAsync(id,ct);var saved=SubmissionEvidence.Read(app,submissionRevision);return await Prepare(app,saved.Payload.Preferences,saved.Payload.ExamResults,"Submitted",saved.Revision,classId,ct);},ct);
        return await Calculate(prepared,ct);
    }
    private static void ValidateClass(int? id) {if(id is <=0) throw new ApiFailureException(400,"invalid_class","Use a positive selected class ID.");}
    private async Task<T> Read<T>(Func<Task<T>> action,CancellationToken ct)
    {try{return await unit.ReadAsync(action,ct);}catch(ConfigurationConflictException){throw new ApiFailureException(409,"preview_conflict","Application/configuration changed. Reload before previewing.");}}
    private async Task<PreparedApplicationPreview> Prepare(Application app,IReadOnlyList<PreferenceResponse> preferences,IReadOnlyList<ExamResultResponse> scores,string source,int? submission,int? classId,CancellationToken ct)
    {
        if(classId.HasValue&&!preferences.Any(p=>p.ClassId==classId)) throw new ApiFailureException(400,"class_not_preferred","Select a class from this application's recorded preferences.");
        var selected=preferences.Where(p=>!classId.HasValue||p.ClassId==classId).OrderBy(p=>p.Position).ToArray();
        var classes=await store.ClassesAsync(selected.Select(p=>p.ClassId).ToArray(),ct);var requests=new List<ScoreCalculationRequest>();
        foreach(var preference in selected)
        {
            var c=classes.SingleOrDefault(x=>x.Id==preference.ClassId);
            if(c is null||c.CampaignId!=app.CampaignId||c.ScoreFormulaId!=preference.ScoreFormulaId||c.ScoreFormula.Version!=preference.FormulaVersion) throw new ApiFailureException(409,"preview_formula_changed","The recorded preference/formula version is inconsistent.");
            var ids=c.ScoreFormula.Components.Select(x=>x.SubjectId).ToHashSet();if(c.EligibilitySubjectId.HasValue) ids.Add(c.EligibilitySubjectId.Value);
            var e=c.EligibilitySubject;
            requests.Add(new(ScoreFormulaMapper.Definition(c.ScoreFormula),new CandidateScoreContext {ApplicationId=app.Id,ApplicationRevision=app.Revision,SubmissionRevision=submission,ClassId=c.Id,
                Results=scores.Where(x=>ids.Contains(x.SubjectId)).Select(x=>new ScoreInput(x.SubjectId,x.Score)).ToArray(),
                Eligibility=e is null?null:new(e.Id,e.Code,e.MinimumScore,e.MaximumScore,c.MinimumEligibilityScore!.Value)}));
        }
        return new(app.Id,app.Revision,Convert.ToBase64String(app.RowVersion),submission,source,selected.Select(p=>(p.ClassId,p.ClassName,p.Position)).ToArray(),new() {Items=requests});
    }
    private async Task<ApplicationScorePreviewResponse> Calculate(PreparedApplicationPreview input,CancellationToken ct)
    {
        if(input.Request.Items.Count==0) return new(input.ApplicationId,input.Revision,input.RowVersion,input.SubmissionRevision,input.Source,[]);
        // Network I/O happens after releasing the Admission read lock. The response identifies the exact observed input revision.
        var result=await client.PreviewAsync(input.Request,ct);
        return new(input.ApplicationId,input.Revision,input.RowVersion,input.SubmissionRevision,input.Source,input.Classes.Select((c,i)=>new ClassScorePreviewResponse(c.ClassId,c.Name,c.Position,result.Results[i])).ToArray());
    }
}
