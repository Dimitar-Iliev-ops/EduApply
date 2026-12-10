using EduApply.Admission.DAL.Applications;
namespace EduApply.Admission.DAL.Reviews;
public sealed class ApplicationReview
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public Application Application { get; set; } = null!;
    public int SubmissionRevision { get; set; }
    public ApplicationSubmissionSnapshot Submission { get; set; } = null!;
    public string ReviewerId { get; set; } = "";
    public ReviewStatus Status { get; set; } = ReviewStatus.InProgress;
    public ReviewDecision? Decision { get; set; }
    public string Comment { get; set; } = "";
    public DateTimeOffset StartedUtc { get; set; }
    public DateTimeOffset? CompletedUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
