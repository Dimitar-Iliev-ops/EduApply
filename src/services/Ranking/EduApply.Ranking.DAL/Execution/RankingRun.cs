namespace EduApply.Ranking.DAL.Execution;
public sealed class RankingRun
{
 public Guid Id {get;set;}
 public int CampaignId {get;set;}
 public int StageId {get;set;}
 public int Version {get;set;}
 public Guid RequestId {get;set;}
 public string RequestHash {get;set;}="";
 public string AdministratorId {get;set;}="";
 public string Status {get;set;}="Pending";
 public DateTimeOffset CreatedUtc {get;set;}
 public DateTimeOffset? StartedUtc {get;set;}
 public DateTimeOffset? CompletedUtc {get;set;}
 public DateTimeOffset? PublishedUtc {get;set;}
 public string? PublishedBy {get;set;}
 public string? FailureCode {get;set;}
 public byte[] RowVersion {get;set;}=[];
}
