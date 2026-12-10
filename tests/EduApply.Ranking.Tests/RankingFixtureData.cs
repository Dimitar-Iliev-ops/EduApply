using EduApply.Ranking.BLL.RankingInputs;
using EduApply.Ranking.BLL.Scoring;
namespace EduApply.Ranking.Tests;
public static class RankingFixtureData
{
 public static RankingInput Worked()=>new() {
  ApplicationsOpenUtc=DateTimeOffset.Parse("2027-01-01T00:00:00Z"),ApplicationsCloseUtc=DateTimeOffset.Parse("2027-01-02T00:00:00Z"),ReviewOpenUtc=DateTimeOffset.Parse("2027-01-02T00:00:00Z"),CorrectionDeadlineUtc=DateTimeOffset.Parse("2027-01-03T00:00:00Z"),ReviewCloseUtc=DateTimeOffset.Parse("2027-01-04T00:00:00Z"),
  CampaignId=1,StageId=1,StageSequence=1,CapturedUtc=DateTimeOffset.Parse("2027-01-05T00:00:00Z"),RankingAvailableUtc=DateTimeOffset.Parse("2027-01-05T00:00:00Z"),PublicationNotBeforeUtc=DateTimeOffset.Parse("2027-01-06T00:00:00Z"),
  TiePolicy=new() {Mathematics=new(1,"MATH","ExamScore",0,500),Bulgarian=new(2,"BG","ExamScore",0,500),GradeSubjects=[new(10,new(3,"GRADE","Grade",2,6)),new(20,new(3,"GRADE","Grade",2,6))]},
  Classes=[Room(10,1,1,"WeightedExams"),Room(20,1,2,"NormalizedWeightedExams")],
  Candidates=[Candidate(1,1,400,450),Candidate(2,2,420,390)]
 };
 public static RankingClassInput Room(int id,int capacity,int subject,string strategy="WeightedExams")=>new(id,"Class "+id,capacity,new ScoreFormulaDefinition {
  FormulaId=id,DefinitionId=Guid.Parse("11111111-1111-1111-1111-111111111111"),Version=1,Name="Formula "+id,StrategyKey=strategy,MaximumScore=500,
  Components=[new(subject,subject==1?"MATH":"BG","Exam", "ExamScore",0,500,1,1)]},null);
 public static RankingCandidateInput Candidate(int id,long registration,decimal math,decimal bg,decimal? grade=null)=>new(id,"subject-"+id,registration,1,1,"Approved",DateTimeOffset.Parse("2027-01-02T00:00:00Z"),
  new[]{new ScoreInput(1,math),new ScoreInput(2,bg)}.Concat(grade.HasValue?[new ScoreInput(3,grade.Value)]:[]).ToArray(),[new(10,1,10,1),new(20,2,20,1)]);
}
