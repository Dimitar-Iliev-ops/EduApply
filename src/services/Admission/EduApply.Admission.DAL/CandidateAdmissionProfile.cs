namespace EduApply.Admission.DAL;
public sealed class CandidateAdmissionProfile
{
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public int Id { get; set; }
    public string IdentitySubjectId { get; set; } = "";
    public string FullName { get; set; } = "";
}
