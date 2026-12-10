using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Scoring;
public sealed class ScorePreviewBatchRequest
{
    [Required,MinLength(1),MaxLength(100)] public List<ScoreCalculationRequest> Items {get;init;}=[];
}
