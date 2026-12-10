using EduApply.Admission.BLL.Communication;
using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Configuration;
using EduApply.Admission.DAL.Documents;
namespace EduApply.Admission.BLL.Candidates;
public sealed class ApplicationCompleteness(IProtectedDocumentStorage storage,TimeProvider time)
{
    public IReadOnlyList<ValidationIssueResponse> Inspect(Application app,IdentityLookupResponse account) => InspectSubmission(CandidateResponses.Payload(app,account),
        app.Preferences.Select(x=>x.Class).ToArray(),app.ExamResults.Select(x=>x.Subject).ToArray(),app.Documents.ToArray(),app.CampaignId);
    // Candidate submission, commission approval and eligibility share the same data rules, using current or frozen inputs explicitly.
    public IReadOnlyList<ValidationIssueResponse> InspectSubmission(SubmissionPayload payload,IReadOnlyList<SchoolClass> classes,IReadOnlyList<ExamSubject> subjects,IReadOnlyList<ApplicationDocument> metadata,int campaign)
    {
        var issues=new List<ValidationIssueResponse>();
        void Add(string code,string field,string message)=>issues.Add(new(code,field,message));
        var p=payload.PersonalInformation;
        if(string.IsNullOrWhiteSpace(p.FirstName)||string.IsNullOrWhiteSpace(p.LastName)||string.IsNullOrWhiteSpace(p.Email)) Add("account_information_required","profile","Account names and email are required.");
        if(p.DateOfBirth.Year<1900||p.DateOfBirth>DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime)) Add("birth_date_required","profile.dateOfBirth","A valid birth date is required.");
        if(string.IsNullOrWhiteSpace(p.City)||string.IsNullOrWhiteSpace(p.AddressLine)) Add("address_required","profile","City and address are required.");
        if(string.IsNullOrWhiteSpace(payload.PreviousSchoolName)) Add("previous_school_required","previousSchoolName","Previous school information is required.");
        var preferences=payload.Preferences.OrderBy(x=>x.Position).ToArray();
        if(preferences.Length==0) Add("preferences_required","preferences","At least one valid class preference is required.");
        if(preferences.Length>100||!preferences.Select(x=>x.Position).SequenceEqual(Enumerable.Range(1,preferences.Length))||preferences.Select(x=>x.ClassId).Distinct().Count()!=preferences.Length) Add("invalid_preference_order","preferences","Preferences must be distinct and contiguous from 1.");
        var required=new HashSet<int>();
        foreach(var preference in preferences)
        {
            var c=classes.FirstOrDefault(x=>x.Id==preference.ClassId);
            if(c is null||c.CampaignId!=campaign||!c.IsActive||!c.School.IsActive||!c.Program.IsActive||!c.ScoreFormula.IsActive||c.ScoreFormulaId!=preference.ScoreFormulaId||c.ScoreFormula.Version!=preference.FormulaVersion)
            { Add("class_unavailable","preferences","A preference is no longer available for this campaign/version."); continue; }
            foreach(var input in c.ScoreFormula.Components.Where(x=>x.IsRequired)) required.Add(input.SubjectId);
            if(c.EligibilitySubjectId.HasValue) required.Add(c.EligibilitySubjectId.Value);
            if(c.EligibilitySubjectId.HasValue&&c.MinimumEligibilityScore.HasValue&&payload.ExamResults.Any(x=>x.SubjectId==c.EligibilitySubjectId&&x.Score<c.MinimumEligibilityScore.Value))
                Add("class_eligibility_not_met","preferences","A preference's configured minimum result is not met.");
        }
        foreach(var subject in required)
            if(!payload.ExamResults.Any(x=>x.SubjectId==subject)) Add("required_result_missing","examResults","A required configured exam/grade result is missing (subject "+subject+").");
        foreach(var result in payload.ExamResults)
        {
            var subject=subjects.FirstOrDefault(x=>x.Id==result.SubjectId);
            if(subject is null||!subject.IsActive||result.Score<subject.MinimumScore||result.Score>subject.MaximumScore||decimal.Round(result.Score,4)!=result.Score)
                Add("invalid_result","examResults","A result is outside its configured subject scale.");
        }
        if(payload.ExamResults.Select(x=>x.SubjectId).Distinct().Count()!=payload.ExamResults.Count) Add("duplicate_result","examResults","Each subject may appear once.");
        if(payload.Documents.Count(x=>x.Category=="EducationCertificate")!=1) Add("required_document_missing","documents","Exactly one EducationCertificate is required by the project's submission policy.");
        if(payload.Documents.Count>10||payload.Documents.Select(x=>x.Id).Distinct().Count()!=payload.Documents.Count) Add("invalid_documents","documents","Document identifiers/count are invalid.");
        foreach(var document in payload.Documents)
        {
            var stored=metadata.FirstOrDefault(x=>x.Id==document.Id);
            if(stored is null||stored.Sha256!=document.Sha256||stored.Length!=document.Length||stored.Category!=document.Category||stored.ContentType!=document.ContentType||document.Category is not ("EducationCertificate" or "SupportingDocument"))
            { Add("document_unavailable","documents","Submitted document metadata is unavailable or inconsistent.");continue; }
            try { if(!storage.Exists(stored.StorageKey)) Add("document_unavailable","documents","A stored document is unavailable; upload it again before submitting."); }
            catch(Exception e) when(e is InvalidOperationException or IOException or UnauthorizedAccessException) { Add("document_storage_unavailable","documents","Protected document storage is unavailable."); }
        }
        return issues;
    }
}
