namespace EduApply.Ranking.DAL.Execution;
public sealed class RankingInputSnapshot
{
 public Guid Id {get;set;}
 public Guid RunId {get;set;}
 public Guid SourceSnapshotId {get;set;}
 public int SourceVersion {get;set;}
 public string Sha256 {get;set;}="";
 public string PayloadJson {get;set;}="";
 public DateTimeOffset CapturedUtc {get;set;}
}
