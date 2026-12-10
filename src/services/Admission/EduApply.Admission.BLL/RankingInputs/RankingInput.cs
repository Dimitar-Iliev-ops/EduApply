using EduApply.Admission.BLL.Scoring;
namespace EduApply.Admission.BLL.RankingInputs;
public sealed record RankingInput
{
 public int CampaignId {get;init;}
 public int StageId {get;init;}
 public int StageSequence {get;init;}
 public string CampaignName {get;init;}="";
 public string StageName {get;init;}="";
 public string StagePolicy {get;init;}="FirstStageOnly-v1";
 public DateTimeOffset ApplicationsOpenUtc {get;init;}
 public DateTimeOffset ApplicationsCloseUtc {get;init;}
 public DateTimeOffset ReviewOpenUtc {get;init;}
 public DateTimeOffset CorrectionDeadlineUtc {get;init;}
 public DateTimeOffset ReviewCloseUtc {get;init;}
 public DateTimeOffset CapturedUtc {get;init;}
 public DateTimeOffset RankingAvailableUtc {get;init;}
 public DateTimeOffset PublicationNotBeforeUtc {get;init;}
 public RankingTiePolicy TiePolicy {get;init;}=new();
 public IReadOnlyList<RankingClassInput> Classes {get;init;}=[];
 public IReadOnlyList<RankingCandidateInput> Candidates {get;init;}=[];
}
