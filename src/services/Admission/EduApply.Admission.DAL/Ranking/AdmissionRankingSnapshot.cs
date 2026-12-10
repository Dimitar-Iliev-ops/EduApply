namespace EduApply.Admission.DAL.Ranking;
public sealed class AdmissionRankingSnapshot
{
 public Guid Id {get;set;}
 public Guid RequestId {get;set;}
 public int CampaignId {get;set;}
 public int StageId {get;set;}
 public int Version {get;set;}=1;
 public string RequestHash {get;set;}="";
 public string Sha256 {get;set;}="";
 public string PayloadJson {get;set;}="";
 public DateTimeOffset CreatedUtc {get;set;}
}
