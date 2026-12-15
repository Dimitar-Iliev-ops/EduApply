namespace EduApply.Admission.BLL.Reviews;
public sealed record CommissionQueueItemResponse(int Id,long RegistrationNumber,int CampaignId,int StageId,string Status,string CandidateName,DateTimeOffset? SubmittedUtc,long Revision,int SubmissionRevision,string RowVersion,string? ReviewerId,string? ReviewStatus,string CampaignName,string StageName,int DocumentCount);
