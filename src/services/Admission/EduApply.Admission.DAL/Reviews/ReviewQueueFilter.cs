using EduApply.Admission.DAL.Applications;
namespace EduApply.Admission.DAL.Reviews;
public sealed record ReviewQueueFilter(int Page,int PageSize,int? CampaignId,int? StageId,ApplicationStatus? Status,DateTimeOffset? SubmittedFromUtc,DateTimeOffset? SubmittedToUtc,string? CandidateName,long? RegistrationNumber,string? ReviewerId,string? Search,string SortBy,bool Descending);
