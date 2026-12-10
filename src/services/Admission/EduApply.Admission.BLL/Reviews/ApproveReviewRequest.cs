using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Reviews;
public sealed class ApproveReviewRequest
{
    [Required,StringLength(16)] public string RowVersion { get; init; }="";
    [Required,StringLength(16)] public string ReviewRowVersion { get; init; }="";
    [StringLength(1000)] public string? Comment { get; init; }
}
