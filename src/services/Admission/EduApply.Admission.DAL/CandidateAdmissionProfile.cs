using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.DAL;
public sealed class CandidateAdmissionProfile
{
    public int Id { get; set; }
    [MaxLength(450)] public string IdentitySubjectId { get; set; } = "";
    [MaxLength(150)] public string FullName { get; set; } = "";
}
