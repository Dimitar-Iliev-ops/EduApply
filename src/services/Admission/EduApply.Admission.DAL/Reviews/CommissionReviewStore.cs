using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Configuration;
using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL.Reviews;
public sealed class CommissionReviewStore(AdmissionDbContext db)
{
    // All CommissionMembers share the activated-campaign submitted cohort; drafts/unsubmitted correction data are never projected.
    private IQueryable<Application> Scope() => db.Applications.Where(x=>x.Status!=ApplicationStatus.Draft && x.SubmissionRevision>0
        && x.Campaign.Status!=CampaignStatus.Draft && x.Campaign.ConfigurationLockedUtc!=null
        && x.Submissions.Any(s=>s.Revision==x.SubmissionRevision));
    public Task<List<ReviewScopeRow>> ScopeOptionsAsync(CancellationToken ct) => Scope()
        .Select(x => new { x.CampaignId, CampaignName = x.Campaign.Name, x.StageId, StageName = x.Stage.Name })
        .Distinct().OrderBy(x => x.CampaignName).ThenBy(x => x.CampaignId)
        .ThenBy(x => x.StageName).ThenBy(x => x.StageId)
        .Select(x => new ReviewScopeRow(x.CampaignId, x.CampaignName, x.StageId, x.StageName)).ToListAsync(ct);

    public Task<Application?> FindAsync(int id,CancellationToken ct,bool tracking=false)
    {
        var query=Scope().Include(x=>x.Campaign).Include(x=>x.Stage).Include(x=>x.Documents).Include(x=>x.Submissions).Include(x=>x.History).Include(x=>x.Reviews).AsSplitQuery();
        return (tracking?query:query.AsNoTrackingWithIdentityResolution()).SingleOrDefaultAsync(x=>x.Id==id,ct);
    }
    private IQueryable<Application> Filter(int? campaign,int? stage) => Scope().Where(x=>(!campaign.HasValue||x.CampaignId==campaign)&&(!stage.HasValue||x.StageId==stage));
    public async Task<ReviewQueuePage> QueueAsync(ReviewQueueFilter f,CancellationToken ct)
    {
        var rows=from app in Filter(f.CampaignId,f.StageId)
            join submission in db.SubmissionSnapshots on new {ApplicationId=app.Id,Revision=app.SubmissionRevision} equals new {submission.ApplicationId,submission.Revision}
            join review in db.ApplicationReviews on new {ApplicationId=app.Id,Revision=app.SubmissionRevision} equals new {review.ApplicationId,Revision=review.SubmissionRevision} into reviews
            from review in reviews.DefaultIfEmpty()
            select new {app.Id,app.RegistrationNumber,app.CampaignId,app.StageId,app.Status,submission.CandidateName,CampaignName=app.Campaign.Name,StageName=app.Stage.Name,submission.PayloadJson,app.SubmittedUtc,app.Revision,app.SubmissionRevision,app.RowVersion,ReviewerId=review==null?null:review.ReviewerId,ReviewStatus=review==null?(ReviewStatus?)null:review.Status};
        rows=rows.Where(x=>(!f.Status.HasValue||x.Status==f.Status)&&(!f.SubmittedFromUtc.HasValue||x.SubmittedUtc>=f.SubmittedFromUtc)
            &&(!f.SubmittedToUtc.HasValue||x.SubmittedUtc<f.SubmittedToUtc)&& (f.CandidateName==null||x.CandidateName.Contains(f.CandidateName))
            &&(!f.RegistrationNumber.HasValue||x.RegistrationNumber==f.RegistrationNumber)&&(f.ReviewerId==null||x.ReviewerId==f.ReviewerId)
            &&(f.Search==null||x.CandidateName.Contains(f.Search)||x.RegistrationNumber.ToString().Contains(f.Search)));
        var total=await rows.LongCountAsync(ct);
        var ordered=(f.SortBy,f.Descending) switch {
            ("candidateName",false)=>rows.OrderBy(x=>x.CandidateName), ("candidateName",true)=>rows.OrderByDescending(x=>x.CandidateName),
            ("registrationNumber",false)=>rows.OrderBy(x=>x.RegistrationNumber),("registrationNumber",true)=>rows.OrderByDescending(x=>x.RegistrationNumber),
            ("status",false)=>rows.OrderBy(x=>x.Status),("status",true)=>rows.OrderByDescending(x=>x.Status),
            (_,false)=>rows.OrderBy(x=>x.SubmittedUtc),_=>rows.OrderByDescending(x=>x.SubmittedUtc)};
        var offset=((long)f.Page-1)*f.PageSize;
        return new(offset>int.MaxValue?[]:await ordered.ThenBy(x=>x.Id).Skip((int)offset).Take(f.PageSize).Select(x=>new ReviewQueueRow(x.Id,x.RegistrationNumber,x.CampaignId,x.StageId,x.Status,x.CandidateName,x.SubmittedUtc,x.Revision,x.SubmissionRevision,x.RowVersion,x.ReviewerId,x.ReviewStatus,x.CampaignName,x.StageName,x.PayloadJson)).ToListAsync(ct),total);
    }
    public Task<List<ReviewStatusCount>> CountsAsync(int? campaign,int? stage,CancellationToken ct) => Filter(campaign,stage).GroupBy(x=>x.Status).Select(g=>new ReviewStatusCount(g.Key,g.LongCount())).ToListAsync(ct);
    public Task<List<ReviewActivityData>> RecentAsync(int? campaign,int? stage,int limit,CancellationToken ct) => db.ApplicationReviews.Where(x=>Filter(campaign,stage).Any(a=>a.Id==x.ApplicationId))
        .OrderByDescending(x=>x.CompletedUtc??x.StartedUtc).ThenByDescending(x=>x.Id).Take(limit)
        .Select(x=>new ReviewActivityData(x.Id,x.ApplicationId,x.Application.RegistrationNumber,x.ReviewerId,x.Status,x.Decision,x.CompletedUtc??x.StartedUtc)).ToListAsync(ct);
    public Task<AdmissionStage?> StageAsync(int id,CancellationToken ct) => db.Stages.Include(x=>x.Campaign).SingleOrDefaultAsync(x=>x.Id==id,ct);
    private IQueryable<Application> Eligible(int campaign,int stage) => Scope().Where(x=>x.CampaignId==campaign && x.StageId==stage && x.Status==ApplicationStatus.Approved
        && x.Reviews.Any(r=>r.SubmissionRevision==x.SubmissionRevision && r.Status==ReviewStatus.Completed && r.Decision==ReviewDecision.Approved));
    public Task<long> EligibleCountAsync(int campaign,int stage,CancellationToken ct) => Eligible(campaign,stage).LongCountAsync(ct);
    public async Task<List<int>> EligibleIdsAsync(int campaign,int stage,int page,int size,CancellationToken ct)
    { var offset=((long)page-1)*size; return offset>int.MaxValue?[]:await Eligible(campaign,stage).OrderBy(x=>x.RegistrationNumber).Skip((int)offset).Take(size).Select(x=>x.Id).ToListAsync(ct); }
}
