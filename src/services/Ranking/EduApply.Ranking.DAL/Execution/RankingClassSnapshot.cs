namespace EduApply.Ranking.DAL.Execution;
public sealed class RankingClassSnapshot
{
 public Guid RunId {get;set;}
 public int ClassId {get;set;}
 public string Name {get;set;}="";
 public int AvailableCapacity {get;set;}
 public string InputJson {get;set;}="";
}
