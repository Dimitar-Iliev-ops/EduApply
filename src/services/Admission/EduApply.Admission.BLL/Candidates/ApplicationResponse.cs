namespace EduApply.Admission.BLL.Candidates;
public sealed record ApplicationResponse(ApplicationSummaryResponse Application, string PreviousSchoolName, string AdditionalInformation, IReadOnlyList<ExamResultResponse> ExamResults, IReadOnlyList<PreferenceResponse> Preferences, IReadOnlyList<DocumentResponse> Documents, SubmissionResponse? LastSubmission);
