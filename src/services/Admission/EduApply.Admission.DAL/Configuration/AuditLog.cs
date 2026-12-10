namespace EduApply.Admission.DAL.Configuration;

public sealed class AuditLog
{
    public long Id { get; set; }
    public string ActorId { get; set; } = "";
    public string Operation { get; set; } = "";
    public string ResourceType { get; set; } = "";
    public string ResourceId { get; set; } = "";
    public DateTimeOffset CreatedUtc { get; set; }
    public string ChangeInformation { get; set; } = "";
    public string CorrelationId { get; set; } = "";
}
