using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Administration;

public class CreateSchoolRequest
{
    [Required, StringLength(32)] public string Code { get; init; } = "";
    [Required, StringLength(150)] public string Name { get; init; } = "";
    [Required, StringLength(100)] public string City { get; init; } = "";
    [StringLength(2000)] public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
}
