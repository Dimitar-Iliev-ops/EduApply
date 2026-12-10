using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Administration;

public class CreateSubjectRequest
{
    [Required, StringLength(32)] public string Code { get; init; } = "";
    [Required, StringLength(150)] public string Name { get; init; } = "";
    [Range(typeof(decimal),"0","1000")] public decimal MinimumScore { get; init; }
    [Range(typeof(decimal),"0.0001","1000")] public decimal MaximumScore { get; init; }
    [Required, StringLength(16)] public string ResultType { get; init; } = "ExamScore";
    public bool IsActive { get; init; } = true;
}
