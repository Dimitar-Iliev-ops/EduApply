using System.Text.Json;
using EduApply.Admission.DAL.Applications;
namespace EduApply.Admission.BLL.Candidates;
internal static class CandidateResponses
{
    public static ApplicationSummaryResponse Summary(Application x) => new(x.Id,x.RegistrationNumber,x.CampaignId,x.StageId,x.Status.ToString(),x.Revision,x.SubmissionRevision,x.CreatedUtc,x.SubmittedUtc,Convert.ToBase64String(x.RowVersion));
    public static ExamResultResponse Result(ExamResult x)=>new(x.SubjectId,x.Subject.Code,x.Subject.ResultType.ToString(),x.Score);
    public static PreferenceResponse Preference(ApplicationPreference x)=>new(x.ClassId,x.Class.Code,x.Class.Name,x.Position,x.Class.ScoreFormulaId,x.Class.ScoreFormula.Version);
    public static DocumentResponse Document(ApplicationDocument x)=>new(x.Id,x.Category,x.FileName,x.ContentType,x.Length,x.Sha256,x.CreatedUtc);
    public static SubmissionPayload Payload(Application app,EduApply.Admission.BLL.Communication.IdentityLookupResponse account)
    {
        var p=app.CandidateProfile;
        return new(new(account.FirstName,account.LastName,account.Email,account.PhoneNumber,p.DateOfBirth??default,p.City,p.AddressLine),app.PreviousSchoolName,app.AdditionalInformation,
            app.ExamResults.Select(Result).ToArray(),app.Preferences.OrderBy(x=>x.Position).Select(Preference).ToArray(),app.Documents.Where(x=>x.RemovedUtc==null).Select(Document).ToArray());
    }
    public static ApplicationResponse Application(Application x)
    {
        var last=x.Submissions.OrderByDescending(s=>s.Revision).FirstOrDefault();
        return new(Summary(x),x.PreviousSchoolName,x.AdditionalInformation,x.ExamResults.OrderBy(r=>r.SubjectId).Select(Result).ToArray(),
            x.Preferences.OrderBy(p=>p.Position).Select(Preference).ToArray(),x.Documents.Where(d=>d.RemovedUtc==null).OrderBy(d=>d.CreatedUtc).Select(Document).ToArray(),
            last is null?null:new(last.Revision,last.CreatedUtc,JsonSerializer.Deserialize<SubmissionPayload>(last.PayloadJson)!));
    }
}
