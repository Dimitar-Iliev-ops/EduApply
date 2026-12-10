using EduApply.Admission.DAL.Configuration;
namespace EduApply.Admission.DAL.Applications;
public sealed class ApplicationSubmissionSnapshot
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public Application Application { get; set; } = null!;
    public int Revision { get; set; }
    public Guid RequestId { get; set; }
    public string Command { get; set; } = "";
    public string SourceRowVersion { get; set; } = "";
    public string CandidateName { get; private set; } = "";
    public string PayloadJson { get; set; } = "";
    public DateTimeOffset CreatedUtc { get; set; }
}
