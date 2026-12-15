namespace EduApply.Admission.BLL.Administration;

public sealed record AdminApplicationResponse(int Id, long RegistrationNumber, int CampaignId, string CampaignName,
    int StageId, string StageName, string? CandidateName, string Status, DateTimeOffset? SubmittedUtc, int SubmissionRevision);
