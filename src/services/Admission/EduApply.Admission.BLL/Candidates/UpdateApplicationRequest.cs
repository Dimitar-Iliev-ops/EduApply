using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Candidates;
public sealed class UpdateApplicationRequest
{
    [Required, StringLength(150)] public string PreviousSchoolName { get; init; } = "";
    [StringLength(1000)] public string? AdditionalInformation { get; init; }
    [Required, StringLength(16)] public string RowVersion { get; init; } = "";
}
