namespace EduApply.Ranking.DAL.Execution;
public sealed class RankingExecutionLog
{
 public long Id {get;set;}
 public Guid RunId {get;set;}
 public DateTimeOffset CreatedUtc {get;set;}
 public string Event {get;set;}="";
 public string ActorId {get;set;}="";
 public string DetailsJson {get;set;}="{}";
}
