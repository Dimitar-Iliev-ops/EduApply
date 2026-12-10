using EduApply.Admission.BLL.Administration;
using EduApply.Admission.DAL.Configuration;
using EduApply.Admission.DAL.Reviews;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Reviews;
public sealed class RankingEligibility(IRequestActor actor,ReviewAccess reads,CommissionReviewStore store,SubmissionEvidence evidence,StageSchedule schedule,TimeProvider time) : IRankingEligibility
{
    public async Task<RankingEligibilityResponse> GetAsync(RankingEligibilityRequest request,CancellationToken ct)
    {
        actor.RequireScope("admission.eligibility.read");ConfigurationGuard.Validate(request);
        return await reads.ReadAsync(async ()=>{
            var stage=await store.StageAsync(request.StageId,ct)??throw new ApiFailureException(404,"stage_not_found","The stage was not found.");
            if(stage.CampaignId!=request.CampaignId) throw new ApiFailureException(400,"stage_campaign_mismatch","The stage belongs to another campaign.");
            if(stage.Campaign.ConfigurationLockedUtc is null||!schedule.Window(stage,stage.Campaign.Status==CampaignStatus.Active).CanRank) throw new ApiFailureException(409,"eligibility_not_available","An active configured campaign and reached ranking availability time are required.");
            var total=await store.EligibleCountAsync(request.CampaignId,request.StageId,ct);var items=new List<EligibleApplicationResponse>();
            foreach(var id in await store.EligibleIdsAsync(request.CampaignId,request.StageId,request.Page,request.PageSize,ct))
            {
                var app=await reads.FindAsync(id,ct);var payload=SubmissionEvidence.Read(app).Payload;
                var issues=await evidence.ValidateAsync(app,payload,ct);
                if(issues.Count>0) throw new ApiFailureException(409,"eligibility_inconsistent","An approved submission is inconsistent. Reconcile its evidence before ranking.");
                // No partial page is returned on missing/corrupt content. This remains a live preflight query, not a run snapshot.
                foreach(var document in payload.Documents) _=await evidence.DocumentAsync(app,document.Id,null,ct);
                var review=app.Reviews.Single(x=>x.SubmissionRevision==app.SubmissionRevision);
                items.Add(new(app.Id,app.RegistrationNumber,app.Revision,app.SubmissionRevision,review.CompletedUtc!.Value,payload.ExamResults,payload.Preferences));
            }
            return new RankingEligibilityResponse(request.CampaignId,request.StageId,time.GetUtcNow(),request.Page,request.PageSize,total,items);
        },ct);
    }
}
