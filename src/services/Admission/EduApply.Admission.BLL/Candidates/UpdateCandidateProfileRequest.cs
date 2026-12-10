using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Candidates;
public sealed class UpdateCandidateProfileRequest
{
    [Required] public DateOnly? DateOfBirth { get; init; }
    [Required, StringLength(100)] public string City { get; init; } = "";
    [Required, StringLength(250)] public string AddressLine { get; init; } = "";
    [Required, StringLength(16)] public string RowVersion { get; init; } = "";
}
