using EduApply.Admission.BLL.Administration;
using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Configuration;
using EduApply.Admission.DAL.Reviews;
using EduApply.ServiceDefaults.Security;
using Microsoft.AspNetCore.Http;
namespace EduApply.Admission.BLL.Reviews;
public sealed class ReviewAccess(IRequestActor actor,CommissionReviewStore store,ConfigurationUnitOfWork unit,TimeProvider time,IHttpContextAccessor http)
{
    public string Reviewer {get {actor.RequireRole("CommissionMember");return actor.SubjectId;}}
    public async Task<Application> FindAsync(int id,CancellationToken ct,bool tracking=false)=>await store.FindAsync(id,ct,tracking)??throw new ApiFailureException(404,"review_application_not_found","The submitted application is outside the review scope or does not exist.");
    public async Task<T> ReadAsync<T>(Func<Task<T>> action,CancellationToken ct)
    { try {return await unit.ReadAsync(action,ct);} catch(ConfigurationConflictException) {throw Conflict();} }
    public async Task<Application> WriteAsync(string operation,Func<Task<Application>> action,CancellationToken ct)
    {
        _=Reviewer;
        try {return await unit.WriteAsync(action,app=>new AuditLog {ActorId=Reviewer,Operation=operation,ResourceType="ApplicationReview",ResourceId=app.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),CreatedUtc=time.GetUtcNow(),ChangeInformation="{}",CorrelationId=http.HttpContext?.TraceIdentifier??"background"},ct);}
        catch(ConfigurationConflictException) {throw Conflict();}
    }
    private static ApiFailureException Conflict()=>new(409,"review_conflict","The review/application changed. Reload before deciding.");
    public static ReviewQueueFilter Filter(CommissionQueueRequest q)
    {
        ConfigurationGuard.Validate(q);
        ApplicationStatus? status=q.Status switch {null=>null,"Submitted"=>ApplicationStatus.Submitted,"UnderReview"=>ApplicationStatus.UnderReview,"Approved"=>ApplicationStatus.Approved,"ReturnedForCorrection"=>ApplicationStatus.ReturnedForCorrection,_=>throw new ApiFailureException(400,"invalid_review_filter","Only submitted cohort statuses are supported.")};
        if(!new[]{"submittedUtc","registrationNumber","candidateName","status"}.Contains(q.SortBy)||q.SubmittedFromUtc?.Offset is {} from&&from!=TimeSpan.Zero||q.SubmittedToUtc?.Offset is {} to&&to!=TimeSpan.Zero||q.SubmittedFromUtc.HasValue&&q.SubmittedToUtc.HasValue&&q.SubmittedFromUtc>=q.SubmittedToUtc)
            throw new ApiFailureException(400,"invalid_review_filter","Use a supported sort and UTC inclusive-from/exclusive-to submission interval.");
        static string? Clean(string? x)=>string.IsNullOrWhiteSpace(x)?null:x.Trim();
        return new(q.Page,q.PageSize,q.CampaignId,q.StageId,status,q.SubmittedFromUtc,q.SubmittedToUtc,Clean(q.CandidateName),q.RegistrationNumber,Clean(q.ReviewerId),Clean(q.Search),q.SortBy,q.Descending);
    }
}
