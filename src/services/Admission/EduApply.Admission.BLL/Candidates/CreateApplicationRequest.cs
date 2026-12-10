using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Candidates;
public sealed class CreateApplicationRequest
{
    [Range(1,int.MaxValue)] public int CampaignId { get; init; }
    [Range(1,int.MaxValue)] public int StageId { get; init; }
}
