using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Candidates;
public sealed class ReplaceExamResultsRequest
{
    [Required, StringLength(16)] public string RowVersion { get; init; } = "";
    [Required, MaxLength(3300)] public List<ExamResultRequest> Results { get; init; } = [];
}
