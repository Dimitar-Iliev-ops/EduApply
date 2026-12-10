using System.Text.Json;
using EduApply.Admission.BLL.Administration;
using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Candidates;
public sealed class CandidateApplications(CandidateAccess access,CandidateApplicationStore store,ICandidateProfileManagement profiles,
    ApplicationCompleteness completeness,StageSchedule schedule,TimeProvider time) : ICandidateApplications
{
    public async Task<PageResponse<ApplicationSummaryResponse>> MineAsync(PageRequest query,CancellationToken ct)
    {
        ConfigurationGuard.Validate(query); var subject=access.Subject;
        return new((await store.MineAsync(subject,query.Page,query.PageSize,ct)).Select(CandidateResponses.Summary).ToArray(),query.Page,query.PageSize,await store.CountAsync(subject,ct));
    }
    public async Task<ApplicationResponse> GetAsync(int id,CancellationToken ct) => CandidateResponses.Application(await access.OwnedAsync(id,ct));
    public async Task<ApplicationResponse> CreateAsync(CreateApplicationRequest request,CancellationToken ct)
    {
        ConfigurationGuard.Validate(request); _=await profiles.GetAsync(ct);
        var app=await access.WriteAsync(async ()=>
        {
            var profile=ConfigurationGuard.Found(await store.ProfileAsync(access.Subject,ct));
            var stage=ConfigurationGuard.Found(await store.StageAsync(request.StageId,ct));
            if(stage.CampaignId!=request.CampaignId) throw new ApiFailureException(400,"stage_campaign_mismatch","The stage does not belong to this campaign.");
            if(stage.Campaign.Status!=CampaignStatus.Active || await store.NextStageAsync(request.CampaignId,time.GetUtcNow(),ct)!=stage.Id)
                throw new ApiFailureException(409,"stage_unavailable","Choose the campaign's earliest application stage that has not closed.");
            if(await store.ExistsAsync(profile.Id,request.CampaignId,ct)) throw new ApiFailureException(409,"duplicate_application","Only one application per candidate and campaign is permitted.");
            var value=new Application { CandidateProfileId=profile.Id,CandidateProfile=profile,CampaignId=stage.CampaignId,Campaign=stage.Campaign,StageId=stage.Id,Stage=stage,
                CreatedUtc=time.GetUtcNow(),UpdatedUtc=time.GetUtcNow() };
            value.History.Add(new ApplicationStatusHistory { ToStatus=ApplicationStatus.Draft,ActorId=access.Subject,CreatedUtc=time.GetUtcNow(),Reason="Draft created",ApplicationRevision=value.Revision });
            store.Add(value); return value;
        },ct);
        return CandidateResponses.Application(app);
    }
    public async Task<ApplicationResponse> UpdateAsync(int id,UpdateApplicationRequest request,CancellationToken ct)
    {
        ConfigurationGuard.Validate(request);
        var app=await access.WriteAsync(async ()=>
        {
            var value=await access.OwnedAsync(id,ct); access.Editable(value,request.RowVersion);
            value.PreviousSchoolName=ConfigurationGuard.Name(request.PreviousSchoolName); value.AdditionalInformation=request.AdditionalInformation?.Trim()??"";
            CandidateAccess.Touch(value,time.GetUtcNow()); return value;
        },ct);
        return CandidateResponses.Application(app);
    }
    public async Task<ApplicationResponse> ResultsAsync(int id,ReplaceExamResultsRequest request,CancellationToken ct)
    {
        ConfigurationGuard.Validate(request);
        var app=await access.WriteAsync(async ()=>
        {
            var value=await access.OwnedAsync(id,ct); access.Editable(value,request.RowVersion);
            if(request.Results.Any(x=>x is null)||request.Results.Select(x=>x.SubjectId).Distinct().Count()!=request.Results.Count)
                throw new ApiFailureException(400,"duplicate_result","Results must be nonnull and contain each subject once.");
            var ids=request.Results.Select(x=>x.SubjectId).ToArray(); var subjects=await store.SubjectsAsync(ids,ct);
            var allowed=await store.AllowedSubjectsAsync(value.CampaignId,ct);
            foreach(var input in request.Results)
            {
                ConfigurationGuard.Validate(input); ConfigurationGuard.Decimal(input.Score);
                var subject=subjects.SingleOrDefault(x=>x.Id==input.SubjectId);
                if(subject is null||!subject.IsActive||!allowed.Contains(input.SubjectId)||input.Score<subject.MinimumScore||input.Score>subject.MaximumScore)
                    throw new ApiFailureException(400,"invalid_result","Use an active campaign input and a score within its configured range.");
            }
            await store.ClearResultsAsync(value,ct);
            foreach(var input in request.Results) value.ExamResults.Add(new ExamResult { SubjectId=input.SubjectId,Subject=subjects.Single(x=>x.Id==input.SubjectId),Score=input.Score });
            CandidateAccess.Touch(value,time.GetUtcNow()); return value;
        },ct);
        return CandidateResponses.Application(app);
    }
    public async Task<ApplicationResponse> PreferencesAsync(int id,ReplacePreferencesRequest request,CancellationToken ct)
    {
        ConfigurationGuard.Validate(request);
        var app=await access.WriteAsync(async ()=>
        {
            var value=await access.OwnedAsync(id,ct); access.Editable(value,request.RowVersion);
            if(request.ClassIds.Any(x=>x<=0)||request.ClassIds.Distinct().Count()!=request.ClassIds.Count) throw new ApiFailureException(400,"duplicate_preference","Preference classes must be valid and distinct.");
            var classes=await store.ClassesAsync(request.ClassIds,ct);
            if(classes.Count!=request.ClassIds.Count || classes.Any(x=>x.CampaignId!=value.CampaignId||!x.IsActive||!x.School.IsActive||!x.Program.IsActive||!x.ScoreFormula.IsActive))
                throw new ApiFailureException(400,"invalid_preference","Use active classes from the application's campaign.");
            // Delete then reinsert inside the same transaction, avoiding transient unique position/class collisions.
            await store.ClearPreferencesAsync(value,ct);
            for(var index=0;index<request.ClassIds.Count;index++) value.Preferences.Add(new ApplicationPreference { CampaignId=value.CampaignId,ClassId=request.ClassIds[index],Class=classes.Single(x=>x.Id==request.ClassIds[index]),Position=index+1 });
            CandidateAccess.Touch(value,time.GetUtcNow()); return value;
        },ct);
        return CandidateResponses.Application(app);
    }
    public async Task<IReadOnlyList<HistoryResponse>> HistoryAsync(int id,CancellationToken ct) => (await access.OwnedAsync(id,ct)).History.OrderBy(x=>x.Id)
        .Select(x=>new HistoryResponse(x.FromStatus?.ToString(),x.ToStatus.ToString(),x.ActorId,x.CreatedUtc,x.Reason,x.ApplicationRevision)).ToArray();
    public async Task<ApplicationValidationResponse> ValidationAsync(int id,CancellationToken ct)
    {
        var account=await access.AccountAsync(ct); var app=await access.OwnedAsync(id,ct); var issues=completeness.Inspect(app,account); var window=schedule.Window(app.Stage,app.Campaign.Status==CampaignStatus.Active);
        return new(issues.Count==0,issues.Count==0&&app.Status==ApplicationStatus.Draft&&window.CanSubmit,issues.Count==0&&app.Status==ApplicationStatus.ReturnedForCorrection&&window.CanCorrect,issues,Convert.ToBase64String(app.RowVersion));
    }
    public async Task<ApplicationResponse> SubmitAsync(int id,SubmitApplicationRequest request,bool resubmit,CancellationToken ct)
    {
        ConfigurationGuard.Validate(request); var account=await access.AccountAsync(ct);
        if(request.RequestId==Guid.Empty) throw new ApiFailureException(400,"request_id_required","A nonempty requestId is required for safe submission retries.");
        var app=await access.WriteAsync(async ()=>
        {
            var value=await access.OwnedAsync(id,ct); var command=resubmit?"resubmit":"submit";
            var replay=value.Submissions.SingleOrDefault(x=>x.RequestId==request.RequestId);
            if(replay is not null)
            {
                if(replay.Command!=command||replay.SourceRowVersion!=request.RowVersion) throw new ApiFailureException(409,"submission_key_reused","The requestId was already used with different data.");
                return value;
            }
            access.Editable(value,request.RowVersion);
            var expected=resubmit?ApplicationStatus.ReturnedForCorrection:ApplicationStatus.Draft;
            var window=schedule.Window(value.Stage,value.Campaign.Status==CampaignStatus.Active);
            if(value.Status!=expected || !ApplicationStateMachine.Permits(value.Status,ApplicationStatus.Submitted) || !(resubmit?window.CanCorrect:window.CanSubmit)) throw new ApiFailureException(409,"submission_period_closed","The application state or submission period does not permit this operation.");
            var issues=completeness.Inspect(value,account);
            if(issues.Count>0) throw new ApiFailureException(400,"incomplete_application",string.Join(" ",issues.Select(x=>x.Message)));
            var from=value.Status; CandidateAccess.Touch(value,time.GetUtcNow()); value.Status=ApplicationStatus.Submitted; value.SubmittedUtc=time.GetUtcNow(); value.SubmissionRevision++;
            var p=value.CandidateProfile;
            var snapshot=new SubmissionPayload(new(account.FirstName,account.LastName,account.Email,account.PhoneNumber,p.DateOfBirth!.Value,p.City,p.AddressLine),
                value.PreviousSchoolName,value.AdditionalInformation,value.ExamResults.Select(CandidateResponses.Result).ToArray(),value.Preferences.OrderBy(x=>x.Position).Select(CandidateResponses.Preference).ToArray(),value.Documents.Where(x=>x.RemovedUtc==null).Select(CandidateResponses.Document).ToArray());
            value.Submissions.Add(new ApplicationSubmissionSnapshot { Revision=value.SubmissionRevision,RequestId=request.RequestId,Command=command,SourceRowVersion=request.RowVersion,PayloadJson=JsonSerializer.Serialize(snapshot),CreatedUtc=time.GetUtcNow() });
            value.History.Add(new ApplicationStatusHistory { FromStatus=from,ToStatus=value.Status,ActorId=access.Subject,CreatedUtc=time.GetUtcNow(),Reason=resubmit?"Corrected application resubmitted":"Application submitted",ApplicationRevision=value.Revision });
            return value;
        },ct);
        return CandidateResponses.Application(app);
    }
    public async Task<ApplicationScorePreviewInput> PreviewInputAsync(int id,int classId,CancellationToken ct)
    {
        var app=await access.OwnedAsync(id,ct); var preference=app.Preferences.SingleOrDefault(x=>x.ClassId==classId)??throw new ApiFailureException(400,"class_not_preferred","Select a class from the owned preference list.");
        var formula=preference.Class.ScoreFormula; var required=formula.Components.Select(x=>x.SubjectId).ToArray();
        if(required.Any(x=>!app.ExamResults.Any(r=>r.SubjectId==x))) throw new ApiFailureException(400,"missing_preview_input","Provide all required inputs before requesting a score preview.");
        return new(app.Id,app.Revision,classId,formula.Id,formula.DefinitionId,formula.Version,formula.StrategyKey,app.ExamResults.Where(x=>required.Contains(x.SubjectId)).Select(CandidateResponses.Result).ToArray());
    }
}
