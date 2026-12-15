using EduApply.Admission.DAL.Applications;

namespace EduApply.Admission.DAL.Administration;

public sealed record AdminApplicationRow(int Id, long RegistrationNumber, int CampaignId, string CampaignName,
    int StageId, string StageName, string? CandidateName, ApplicationStatus Status, DateTimeOffset? SubmittedUtc, int SubmissionRevision);
