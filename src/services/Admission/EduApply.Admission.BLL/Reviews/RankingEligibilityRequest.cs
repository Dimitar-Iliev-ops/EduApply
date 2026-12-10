using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Reviews;
public sealed class RankingEligibilityRequest
{
    [Range(1,int.MaxValue)] public int CampaignId {get;set;}
    [Range(1,int.MaxValue)] public int StageId {get;set;}
    [Range(1,int.MaxValue)] public int Page {get;set;}=1;
    [Range(1,100)] public int PageSize {get;set;}=20;
}
