using EduApply.Ranking.BLL.Scoring;
using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Ranking.BLL.Management;
public sealed class RankingQuery
{
 public int Page {get;init;}=1;
 public int PageSize {get;init;}=20;
 public int? CampaignId {get;init;}
 public int? StageId {get;init;}
 public string? Status {get;init;}
}
