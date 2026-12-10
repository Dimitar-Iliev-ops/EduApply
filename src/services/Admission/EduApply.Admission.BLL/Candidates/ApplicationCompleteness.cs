using EduApply.Admission.BLL.Communication;
using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Documents;
namespace EduApply.Admission.BLL.Candidates;
public sealed class ApplicationCompleteness(IProtectedDocumentStorage storage,TimeProvider time)
{
    public IReadOnlyList<ValidationIssueResponse> Inspect(Application app,IdentityLookupResponse account)
    {
        var issues=new List<ValidationIssueResponse>();
        void Add(string code,string field,string message)=>issues.Add(new(code,field,message));
        var profile=app.CandidateProfile;
        if (string.IsNullOrWhiteSpace(account.FirstName)||string.IsNullOrWhiteSpace(account.LastName)||string.IsNullOrWhiteSpace(account.Email)) Add("account_information_required","profile","Account names and email are required.");
        if (profile.DateOfBirth is not { } birth || birth.Year<1900 || birth>DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime)) Add("birth_date_required","profile.dateOfBirth","A valid birth date is required.");
        if (string.IsNullOrWhiteSpace(profile.City)||string.IsNullOrWhiteSpace(profile.AddressLine)) Add("address_required","profile","City and address are required.");
        if (string.IsNullOrWhiteSpace(app.PreviousSchoolName)) Add("previous_school_required","previousSchoolName","Previous school information is required.");
        var preferences=app.Preferences.OrderBy(x=>x.Position).ToArray();
        if (preferences.Length==0) Add("preferences_required","preferences","At least one valid class preference is required.");
        if (!preferences.Select(x=>x.Position).SequenceEqual(Enumerable.Range(1,preferences.Length)) || preferences.Select(x=>x.ClassId).Distinct().Count()!=preferences.Length) Add("invalid_preference_order","preferences","Preferences must be distinct and contiguous from 1.");
        var required=new HashSet<int>();
        foreach(var preference in preferences)
        {
            var c=preference.Class;
            if (c.CampaignId!=app.CampaignId || !c.IsActive || !c.School.IsActive || !c.Program.IsActive || !c.ScoreFormula.IsActive)
                Add("class_unavailable","preferences","A preference is no longer available for this campaign.");
            foreach(var input in c.ScoreFormula.Components) required.Add(input.SubjectId);
            if(c.EligibilitySubjectId.HasValue) required.Add(c.EligibilitySubjectId.Value);
            if(c.EligibilitySubjectId.HasValue && c.MinimumEligibilityScore.HasValue)
            {
                var result=app.ExamResults.SingleOrDefault(x=>x.SubjectId==c.EligibilitySubjectId);
                if(result is not null && result.Score<c.MinimumEligibilityScore.Value) Add("class_eligibility_not_met","preferences","A preference's configured minimum result is not met.");
            }
        }
        foreach(var subject in required)
            if(!app.ExamResults.Any(x=>x.SubjectId==subject)) Add("required_result_missing","examResults","A required configured exam/grade result is missing (subject "+subject+").");
        foreach(var result in app.ExamResults)
            if(!result.Subject.IsActive || result.Score<result.Subject.MinimumScore || result.Score>result.Subject.MaximumScore || decimal.Round(result.Score,4)!=result.Score)
                Add("invalid_result","examResults","A result is outside its configured subject scale.");
        if(app.ExamResults.Select(x=>x.SubjectId).Distinct().Count()!=app.ExamResults.Count) Add("duplicate_result","examResults","Each subject may appear once.");
        var documents=app.Documents.Where(x=>x.RemovedUtc==null).ToArray();
        if(!documents.Any(x=>x.Category=="EducationCertificate")) Add("required_document_missing","documents","An EducationCertificate document is required by the project's submission policy.");
        foreach(var document in documents)
        {
            try { if(!storage.Exists(document.StorageKey)) Add("document_unavailable","documents","A stored document is unavailable; upload it again before submitting."); }
            catch(InvalidOperationException) { Add("document_storage_unavailable","documents","Protected document storage is unavailable."); }
        }
        return issues;
    }
}
