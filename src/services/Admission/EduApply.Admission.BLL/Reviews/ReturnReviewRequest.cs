using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Reviews;
public sealed class ReturnReviewRequest
{
    [Required,StringLength(16)] public string RowVersion { get; init; }="";
    [Required,StringLength(16)] public string ReviewRowVersion { get; init; }="";
    [Required,StringLength(1000,MinimumLength=10)] public string Comment { get; init; }="";
}
