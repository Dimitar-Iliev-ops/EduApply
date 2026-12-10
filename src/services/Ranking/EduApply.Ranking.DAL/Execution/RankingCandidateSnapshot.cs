namespace EduApply.Ranking.DAL.Execution;
public sealed class RankingCandidateSnapshot
{
 public Guid RunId {get;set;}
 public int ApplicationId {get;set;}
 public string IdentitySubjectId {get;set;}="";
 public long RegistrationNumber {get;set;}
 public string InputJson {get;set;}="";
}
