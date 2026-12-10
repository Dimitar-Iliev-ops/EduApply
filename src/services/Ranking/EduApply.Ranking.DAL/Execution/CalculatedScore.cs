namespace EduApply.Ranking.DAL.Execution;
public sealed class CalculatedScore
{
 public Guid RunId {get;set;}
 public int ApplicationId {get;set;}
 public int ClassId {get;set;}
 public int PreferencePosition {get;set;}
 public decimal Score {get;set;}
 public decimal? Mathematics {get;set;}
 public decimal? Bulgarian {get;set;}
 public decimal? Grade {get;set;}
 public bool IsEligible {get;set;}
 public string BreakdownJson {get;set;}="";
}
