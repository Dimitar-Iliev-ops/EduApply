using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Profiles;
public sealed class ProvisionCandidateProfileRequest
{
    [Required, StringLength(150, MinimumLength = 1)] public string FullName { get; init; } = "";
}
