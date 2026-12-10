namespace EduApply.Admission.BLL.Candidates;
public sealed record ApplicationValidationResponse(bool IsComplete, bool CanSubmitNow, bool CanResubmitNow, IReadOnlyList<ValidationIssueResponse> Issues, string RowVersion);
