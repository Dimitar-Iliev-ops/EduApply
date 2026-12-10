namespace EduApply.Admission.BLL.Candidates;
public sealed record SubmissionResponse(int Revision, DateTimeOffset CreatedUtc, SubmissionPayload Payload);
