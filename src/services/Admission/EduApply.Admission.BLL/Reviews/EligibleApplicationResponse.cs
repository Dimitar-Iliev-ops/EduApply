using EduApply.Admission.BLL.Candidates;
namespace EduApply.Admission.BLL.Reviews;
public sealed record EligibleApplicationResponse(int ApplicationId,long RegistrationNumber,long ApplicationRevision,int SubmissionRevision,DateTimeOffset ApprovedUtc,IReadOnlyList<ExamResultResponse> ExamResults,IReadOnlyList<PreferenceResponse> Preferences);
