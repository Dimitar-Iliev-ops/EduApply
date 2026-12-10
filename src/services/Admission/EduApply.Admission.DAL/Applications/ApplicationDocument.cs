using EduApply.Admission.DAL.Configuration;
namespace EduApply.Admission.DAL.Applications;
public sealed class ApplicationDocument
{
    public Guid Id { get; set; }
    public int ApplicationId { get; set; }
    public Application Application { get; set; } = null!;
    public Guid StorageKey { get; set; }
    public string Category { get; set; } = "";
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long Length { get; set; }
    public string Sha256 { get; set; } = "";
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? RemovedUtc { get; set; }
    public bool CanPurgeFile { get; set; }
}
