using EduApply.Admission.DAL.Applications;
namespace EduApply.Admission.DAL.Reviews;
public sealed record ReviewQueueRow(int Id,long RegistrationNumber,int CampaignId,int StageId,ApplicationStatus Status,string CandidateName,DateTimeOffset? SubmittedUtc,long Revision,int SubmissionRevision,byte[] RowVersion,string? ReviewerId,ReviewStatus? ReviewStatus,string CampaignName,string StageName,string SubmissionPayloadJson);
