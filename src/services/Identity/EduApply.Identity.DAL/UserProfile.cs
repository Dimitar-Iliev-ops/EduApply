namespace EduApply.Identity.DAL;
public sealed class UserProfile
{
    public string UserId { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProvisionedUtc { get; set; }
    public DateTimeOffset? LastProvisionAttemptUtc { get; set; }
}
