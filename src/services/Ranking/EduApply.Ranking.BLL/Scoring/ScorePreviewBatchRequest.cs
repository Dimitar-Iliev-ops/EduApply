using System.ComponentModel.DataAnnotations;
namespace EduApply.Ranking.BLL.Scoring;
public sealed class ScorePreviewBatchRequest
{
    [Required,MinLength(1),MaxLength(100)] public List<ScoreCalculationRequest> Items {get;init;}=[];
}
