using EduApply.Admission.DAL.Configuration;
namespace EduApply.Admission.DAL.Applications;
public sealed class Application
{
    public int Id { get; set; }
    public long RegistrationNumber { get; set; }
    public int CandidateProfileId { get; set; }
    public CandidateAdmissionProfile CandidateProfile { get; set; } = null!;
    public int CampaignId { get; set; }
    public AdmissionCampaign Campaign { get; set; } = null!;
    public int StageId { get; set; }
    public AdmissionStage Stage { get; set; } = null!;
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Draft;
    public string PreviousSchoolName { get; set; } = "";
    public string AdditionalInformation { get; set; } = "";
    public long Revision { get; set; } = 1;
    public int SubmissionRevision { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
    public DateTimeOffset? SubmittedUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public ICollection<EduApply.Admission.DAL.Reviews.ApplicationReview> Reviews { get; set; } = new List<EduApply.Admission.DAL.Reviews.ApplicationReview>();
    public ICollection<ExamResult> ExamResults { get; set; } = new List<ExamResult>();
    public ICollection<ApplicationPreference> Preferences { get; set; } = new List<ApplicationPreference>();
    public ICollection<ApplicationDocument> Documents { get; set; } = new List<ApplicationDocument>();
    public ICollection<ApplicationStatusHistory> History { get; set; } = new List<ApplicationStatusHistory>();
    public ICollection<ApplicationSubmissionSnapshot> Submissions { get; set; } = new List<ApplicationSubmissionSnapshot>();
}
