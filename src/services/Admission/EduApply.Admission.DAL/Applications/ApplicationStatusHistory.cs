using EduApply.Admission.DAL.Configuration;
namespace EduApply.Admission.DAL.Applications;
public sealed class ApplicationStatusHistory
{
    public long Id { get; set; }
    public int ApplicationId { get; set; }
    public Application Application { get; set; } = null!;
    public ApplicationStatus? FromStatus { get; set; }
    public ApplicationStatus ToStatus { get; set; }
    public string ActorId { get; set; } = "";
    public DateTimeOffset CreatedUtc { get; set; }
    public string Reason { get; set; } = "";
    public long ApplicationRevision { get; set; }
}
