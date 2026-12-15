namespace EduApply.Admission.DAL.Administration;

public sealed record AdminAdmissionTotals(long Candidates, long Applications, long Approved, long Pending, long Returned,
    long Drafts, long ActiveCampaigns, long AvailablePlaces, IReadOnlyList<AdminSubmissionCount> Submissions,
    IReadOnlyList<AdminCampaignCount> Campaigns);
