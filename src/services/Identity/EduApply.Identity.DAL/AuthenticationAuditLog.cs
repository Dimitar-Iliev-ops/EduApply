namespace EduApply.Identity.DAL;
public sealed class AuthenticationAuditLog
{
    public long Id { get; set; }
    public string? UserId { get; set; }
    public string Event { get; set; } = "";
    public bool Success { get; set; }
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
}
