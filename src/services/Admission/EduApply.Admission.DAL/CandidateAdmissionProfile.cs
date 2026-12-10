namespace EduApply.Admission.DAL;
public sealed class CandidateAdmissionProfile
{
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public int Id { get; set; }
    public string IdentitySubjectId { get; set; } = "";
    public DateOnly? DateOfBirth { get; set; }
    public string City { get; set; } = "";
    public string AddressLine { get; set; } = "";
    public long Revision { get; set; } = 1;
    public byte[] RowVersion { get; set; } = [];
    public string FullName { get; set; } = "";
}
