using EduApply.Admission.BLL.Communication;
using EduApply.Admission.DAL;
using EduApply.Admission.DAL.Applications;
using EduApply.Admission.BLL.Administration;
using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Candidates;
public sealed class CandidateAccess(IRequestActor actor,CandidateApplicationStore store,IIdentityLookupClient identities,ConfigurationUnitOfWork unit,TimeProvider time,Microsoft.AspNetCore.Http.IHttpContextAccessor http)
{
    public string Subject { get { actor.RequireRole("Candidate"); return actor.SubjectId; } }
    public async Task<IdentityLookupResponse> AccountAsync(CancellationToken ct)
    {
        var subject=Subject;
        try
        {
            var account=await identities.GetAsync(subject,ct);
            if (account.SubjectId!=subject || !account.IsActive || !account.Roles.Contains("Candidate")) throw new ApiFailureException(401,"inactive_candidate","The candidate account is unavailable.");
            return account;
        }
        catch(HttpRequestException) { throw new ApiFailureException(503,"identity_unavailable","Account information is temporarily unavailable."); }
        catch(OperationCanceledException) when(!ct.IsCancellationRequested) { throw new ApiFailureException(503,"identity_unavailable","Account information is temporarily unavailable."); }
    }
    public async Task<Application> OwnedAsync(int id,CancellationToken ct) => await store.OwnedAsync(id,Subject,ct)
        ?? throw new ApiFailureException(404,"application_not_found","The application was not found.");
    public void Editable(Application app,string rowVersion)
    {
        ConfigurationGuard.Revision(app.RowVersion,rowVersion);
        if (app.Campaign.Status!=CampaignStatus.Active) throw new ApiFailureException(409,"inactive_campaign","The campaign is not active.");
        var now=time.GetUtcNow();
        var allowed=app.Status==ApplicationStatus.Draft ? now<app.Stage.ApplicationsCloseUtc
            : app.Status==ApplicationStatus.ReturnedForCorrection && now>=app.Stage.ReviewOpenUtc && now<app.Stage.CorrectionDeadlineUtc;
        if (!allowed) throw new ApiFailureException(409,"application_locked","Only a draft before closing or a returned application within its correction period is editable.");
    }
    public static void Touch(Application app,DateTimeOffset now)
    {
        if (app.Revision==long.MaxValue) throw new ApiFailureException(409,"revision_exhausted","A new revision cannot be created.");
        app.Revision++; app.UpdatedUtc=now;
    }
    public async Task<T> WriteAsync<T>(Func<Task<T>> action,CancellationToken ct)
    {
        _=Subject;
        try { return await unit.WriteAsync(action,_=>new AuditLog { ActorId=actor.SubjectId,Operation="CandidateWrite",ResourceType=typeof(T).Name,ResourceId=(_ is Application a?a.Id:_ is CandidateAdmissionProfile p?p.Id:0).ToString(System.Globalization.CultureInfo.InvariantCulture),CreatedUtc=time.GetUtcNow(),ChangeInformation="{}",CorrelationId=http.HttpContext?.TraceIdentifier??"background" },ct); }
        catch(ConfigurationConflictException) { throw new ApiFailureException(409,"application_conflict","The application changed or conflicts with an existing application. Reload and retry."); }
    }
}
