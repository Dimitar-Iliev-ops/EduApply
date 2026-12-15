using EduApply.Ranking.BLL.Scoring;
using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Ranking.BLL.Management;
public sealed class RankingResultsQuery
{
 public int Page {get;init;}=1;
 public int PageSize {get;init;}=20;
 public int? ClassId {get;init;}
 public int[] ClassIds {get;init;}=[];
 public bool? Assigned {get;init;}
 public long? RegistrationNumber {get;init;}
 public int? PreferencePosition {get;init;}
 public decimal? MinimumAssignedScore {get;init;}
}
