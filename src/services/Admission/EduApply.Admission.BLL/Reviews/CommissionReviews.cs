using EduApply.Admission.BLL.Administration;
using EduApply.Admission.BLL.Candidates;
using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Configuration;
using EduApply.Admission.DAL.Reviews;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Reviews;
public sealed class CommissionReviews(ReviewAccess access,CommissionReviewStore store,SubmissionEvidence evidence,StageSchedule schedule,TimeProvider time) : ICommissionReviews
{
    public async Task<PageResponse<CommissionQueueItemResponse>> QueueAsync(CommissionQueueRequest request,CancellationToken ct)
    {
        _=access.Reviewer;var filter=ReviewAccess.Filter(request);
        return await access.ReadAsync(async ()=>{var page=await store.QueueAsync(filter,ct);return new PageResponse<CommissionQueueItemResponse>(page.Items.Select(ReviewResponses.Queue).ToArray(),request.Page,request.PageSize,page.Total);},ct);
    }
    public Task<IReadOnlyList<ReviewScopeResponse>> ScopeOptionsAsync(CancellationToken ct)
    {
        _ = access.Reviewer;
        return access.ReadAsync<IReadOnlyList<ReviewScopeResponse>>(async () =>
        {
            var rows = await store.ScopeOptionsAsync(ct);
            return rows.Select(row => new ReviewScopeResponse(row.CampaignId, row.CampaignName, row.StageId, row.StageName)).ToArray();
        }, ct);
    }

    public async Task<CommissionDashboardResponse> DashboardAsync(CommissionDashboardRequest request,CancellationToken ct)
    {
        _=access.Reviewer;ConfigurationGuard.Validate(request);
        return await access.ReadAsync(async ()=>{
            var counts=await store.CountsAsync(request.CampaignId,request.StageId,ct);long Count(ApplicationStatus status)=>counts.Where(x=>x.Status==status).Sum(x=>x.Count);
            var recent=await store.RecentAsync(request.CampaignId,request.StageId,request.RecentLimit,ct);
            return new CommissionDashboardResponse("All activated-campaign submitted applications; no school/campaign assignments",time.GetUtcNow(),counts.Sum(x=>x.Count),Count(ApplicationStatus.Submitted),Count(ApplicationStatus.UnderReview),Count(ApplicationStatus.Approved),Count(ApplicationStatus.ReturnedForCorrection),recent.Select(x=>new ReviewActivityResponse(x.ReviewId,x.ApplicationId,x.RegistrationNumber,x.ReviewerId,x.Status.ToString(),x.Decision?.ToString(),x.OccurredUtc)).ToArray());
        },ct);
    }
    public async Task<ReviewDetailsResponse> GetAsync(int id,CancellationToken ct)
    { _=access.Reviewer;return await access.ReadAsync(async ()=>await Details(await access.FindAsync(id,ct),ct),ct); }
    private async Task<ReviewDetailsResponse> Details(Application app,CancellationToken ct)
    {
        var submission=SubmissionEvidence.Read(app);var window=schedule.Window(app.Stage,app.Campaign.Status==CampaignStatus.Active);
        var review=app.Reviews.SingleOrDefault(x=>x.SubmissionRevision==app.SubmissionRevision);
        var owns=review is {Status:ReviewStatus.InProgress}&&review.ReviewerId==access.Reviewer;
        var preview = await evidence.PreviewInputsAsync(app, submission.Payload, ct);
        return new(CandidateResponses.Summary(app),submission,app.Reviews.OrderBy(x=>x.SubmissionRevision).Select(ReviewResponses.Review).ToArray(),
            app.History.OrderBy(x=>x.Id).Select(x=>new HistoryResponse(x.FromStatus?.ToString(),x.ToStatus.ToString(),x.ActorId,x.CreatedUtc,x.Reason,x.ApplicationRevision)).ToArray(),
            preview.Scores,app.Status==ApplicationStatus.Submitted&&window.CanReview,app.Status==ApplicationStatus.UnderReview&&owns&&window.CanReview,app.Status==ApplicationStatus.UnderReview&&owns&&window.CanReview&&window.CanCorrect,app.Campaign.Name,app.Stage.Name,preview.Classes);
    }
    public async Task<ReviewDetailsResponse> StartAsync(int id,StartReviewRequest request,CancellationToken ct)
    {
        _=access.Reviewer;ConfigurationGuard.Validate(request);
        await access.WriteAsync("StartReview",async ()=>{
            var app=await access.FindAsync(id,ct,true);ConfigurationGuard.Revision(app.RowVersion,request.RowVersion);
            if(!schedule.Window(app.Stage,app.Campaign.Status==CampaignStatus.Active).CanReview||!ApplicationStateMachine.Permits(app.Status,ApplicationStatus.UnderReview)||app.Reviews.Any(x=>x.SubmissionRevision==app.SubmissionRevision)) throw new ApiFailureException(409,"review_not_available","A submitted revision in its active review period is required.");
            var from=app.Status;CandidateAccess.Touch(app,time.GetUtcNow());app.Status=ApplicationStatus.UnderReview;
            app.Reviews.Add(new() {ReviewerId=access.Reviewer,SubmissionRevision=app.SubmissionRevision,StartedUtc=time.GetUtcNow()});
            History(app,from,"Review started");return app;
        },ct);return await GetAsync(id,ct);
    }
    public Task<ReviewDetailsResponse> ApproveAsync(int id,ApproveReviewRequest request,CancellationToken ct)
    { _=access.Reviewer;ConfigurationGuard.Validate(request);return DecideAsync(id,request.RowVersion,request.ReviewRowVersion,request.Comment,false,ct); }
    public Task<ReviewDetailsResponse> ReturnAsync(int id,ReturnReviewRequest request,CancellationToken ct)
    { _=access.Reviewer;ConfigurationGuard.Validate(request);return DecideAsync(id,request.RowVersion,request.ReviewRowVersion,request.Comment,true,ct); }
    private async Task<ReviewDetailsResponse> DecideAsync(int id,string version,string reviewVersion,string? input,bool returned,CancellationToken ct)
    {
        var comment=input?.Trim()??"";
        if(comment.Any(c=>char.IsControl(c)&&c is not ('\r' or '\n' or '\t'))||returned&&(comment.Length<10||comment.Count(char.IsLetterOrDigit)<3)) throw new ApiFailureException(400,"review_comment_required","A return requires a meaningful comment of 10–1000 characters containing letters/digits.");
        await access.WriteAsync(returned?"ReturnApplication":"ApproveApplication",async ()=>{
            var app=await access.FindAsync(id,ct,true);ConfigurationGuard.Revision(app.RowVersion,version);
            var review=app.Reviews.SingleOrDefault(x=>x.SubmissionRevision==app.SubmissionRevision);
            var target=returned?ApplicationStatus.ReturnedForCorrection:ApplicationStatus.Approved;
            var window=schedule.Window(app.Stage,app.Campaign.Status==CampaignStatus.Active);
            if(review is null||review.Status!=ReviewStatus.InProgress||review.ReviewerId!=access.Reviewer||!window.CanReview||returned&&!window.CanCorrect||!ApplicationStateMachine.Permits(app.Status,target)) throw new ApiFailureException(409,"review_conflict","Only the assigned reviewer may decide the current open review during its permitted period.");
            ConfigurationGuard.Revision(review.RowVersion,reviewVersion);
            if(!returned)
            {
                var payload=SubmissionEvidence.Read(app).Payload;var issues=await evidence.ValidateAsync(app,payload,ct);
                if(issues.Count>0) throw new ApiFailureException(409,"submission_inconsistent",string.Join(" ",issues.Select(x=>x.Message)));
                foreach(var document in payload.Documents) _=await evidence.DocumentAsync(app,document.Id,null,ct);
            }
            var from=app.Status;CandidateAccess.Touch(app,time.GetUtcNow());app.Status=target;
            review.Status=ReviewStatus.Completed;review.Decision=returned?ReviewDecision.ReturnedForCorrection:ReviewDecision.Approved;review.Comment=comment;review.CompletedUtc=time.GetUtcNow();
            History(app,from,returned?comment:(comment.Length>0?comment:"Application approved"));return app;
        },ct);return await GetAsync(id,ct);
    }
    private void History(Application app,ApplicationStatus from,string reason)=>app.History.Add(new() {FromStatus=from,ToStatus=app.Status,ActorId=access.Reviewer,CreatedUtc=time.GetUtcNow(),Reason=reason,ApplicationRevision=app.Revision});
    public async Task<IReadOnlyList<ApplicationReviewResponse>> ReviewsAsync(int id,CancellationToken ct)
    { _=access.Reviewer;return await access.ReadAsync(async ()=>(IReadOnlyList<ApplicationReviewResponse>)(await access.FindAsync(id,ct)).Reviews.OrderBy(x=>x.SubmissionRevision).Select(ReviewResponses.Review).ToArray(),ct); }
    public async Task<DocumentContent> DocumentAsync(int id,Guid documentId,int? submissionRevision,CancellationToken ct)
    {
        _=access.Reviewer;if(submissionRevision is <=0) throw new ApiFailureException(400,"invalid_submission_revision","Use a positive submitted revision.");
        return await access.ReadAsync(async ()=>await evidence.DocumentAsync(await access.FindAsync(id,ct),documentId,submissionRevision,ct),ct);
    }
}
