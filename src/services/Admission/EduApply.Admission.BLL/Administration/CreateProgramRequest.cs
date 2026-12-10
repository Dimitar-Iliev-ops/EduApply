using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Administration;

public class CreateProgramRequest
{
    [Range(1,int.MaxValue)] public int SchoolId { get; init; }
    [Required, StringLength(32)] public string Code { get; init; } = "";
    [Required, StringLength(150)] public string Name { get; init; } = "";
    [StringLength(2000)] public string? Description { get; init; }
    [StringLength(150)] public string? Specialty { get; init; }
    [StringLength(150)] public string? StudyProfile { get; init; }
    public bool IsActive { get; init; } = true;
}
