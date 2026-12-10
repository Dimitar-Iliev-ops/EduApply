namespace EduApply.Ranking.DAL.Execution;
public sealed class RankingResult
{
 public Guid RunId {get;set;}
 public int ApplicationId {get;set;}
 public int? ClassId {get;set;}
 public int? PreferencePosition {get;set;}
 public string Reason {get;set;}="";
}
