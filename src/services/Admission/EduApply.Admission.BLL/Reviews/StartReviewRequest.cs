using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Reviews;
public sealed class StartReviewRequest
{
    [Required,StringLength(16)] public string RowVersion { get; init; }="";
}
