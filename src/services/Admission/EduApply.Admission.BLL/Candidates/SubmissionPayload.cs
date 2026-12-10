namespace EduApply.Admission.BLL.Candidates;
public sealed record SubmissionPayload(PersonalInformationSnapshot PersonalInformation, string PreviousSchoolName, string AdditionalInformation, IReadOnlyList<ExamResultResponse> ExamResults, IReadOnlyList<PreferenceResponse> Preferences, IReadOnlyList<DocumentResponse> Documents);
