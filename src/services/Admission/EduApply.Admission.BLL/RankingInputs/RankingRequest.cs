using EduApply.Admission.BLL.Scoring;
namespace EduApply.Admission.BLL.RankingInputs;
public sealed record RankingRequest
{
 public int CampaignId {get;init;}
 public int StageId {get;init;}
 public Guid RequestId {get;init;}
 public TieBreakRequest TieBreak {get;init;}=new();
}
