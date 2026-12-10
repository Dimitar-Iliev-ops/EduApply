namespace EduApply.Admission.BLL.Reviews;
public sealed record ApplicationReviewResponse(int Id,int ApplicationId,int SubmissionRevision,string ReviewerId,string Status,string? Decision,string Comment,DateTimeOffset StartedUtc,DateTimeOffset? CompletedUtc,string RowVersion);
