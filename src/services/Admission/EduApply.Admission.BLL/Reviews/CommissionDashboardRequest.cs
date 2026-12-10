using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Reviews;
public sealed class CommissionDashboardRequest
{
    [Range(1,int.MaxValue)] public int? CampaignId { get; set; }
    [Range(1,int.MaxValue)] public int? StageId { get; set; }
    [Range(1,20)] public int RecentLimit { get; set; }=10;
}
