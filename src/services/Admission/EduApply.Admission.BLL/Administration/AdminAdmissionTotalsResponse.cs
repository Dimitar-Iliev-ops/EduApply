namespace EduApply.Admission.BLL.Administration;

public sealed record AdminAdmissionTotalsResponse(long Candidates, long Applications, long Approved, long Pending, long Returned,
    long Drafts, long ActiveCampaigns, long AvailablePlaces, IReadOnlyList<AdminSubmissionCountResponse> Submissions,
    IReadOnlyList<AdminCampaignCountResponse> Campaigns);
