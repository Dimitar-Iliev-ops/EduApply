namespace EduApply.Admission.BLL.Candidates;
public sealed record ApplicationSummaryResponse(int Id, long RegistrationNumber, int CampaignId, int StageId, string Status, long Revision, int SubmissionRevision, DateTimeOffset CreatedUtc, DateTimeOffset? SubmittedUtc, string RowVersion);
