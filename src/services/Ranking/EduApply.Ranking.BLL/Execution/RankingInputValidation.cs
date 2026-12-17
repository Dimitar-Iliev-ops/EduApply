using EduApply.Ranking.BLL.RankingInputs;
using EduApply.Ranking.BLL.Scoring;
namespace EduApply.Ranking.BLL.Execution;
public static class RankingInputValidation
{
 public static void Validate(RankingInput input,IScoreCalculationService calculator)
 {
  void Require([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] bool ok,string code) {if(!ok) throw new RankingDataException(code);}
  Require(input is not null,"input_missing");
  Require(input!.CampaignId>0&&input.StageId>0&&input.StageSequence==1&&input.StagePolicy=="FirstStageOnly-v1","unsupported_stage_policy");
  Require(input.ApplicationsOpenUtc<input.ApplicationsCloseUtc&&input.ApplicationsCloseUtc<=input.ReviewOpenUtc&&input.ReviewOpenUtc<input.CorrectionDeadlineUtc&&input.CorrectionDeadlineUtc<=input.ReviewCloseUtc&&input.ReviewCloseUtc<=input.RankingAvailableUtc,"invalid_stage_schedule");
  Require(new[]{input.ApplicationsOpenUtc,input.ApplicationsCloseUtc,input.ReviewOpenUtc,input.CorrectionDeadlineUtc,input.ReviewCloseUtc,input.RankingAvailableUtc,input.PublicationNotBeforeUtc}.All(x=>x.Offset==TimeSpan.Zero),"non_utc_stage_schedule");
  Require(input.CapturedUtc.Offset==TimeSpan.Zero&&input.CapturedUtc>=input.RankingAvailableUtc&&input.PublicationNotBeforeUtc>=input.RankingAvailableUtc,"ranking_time_not_reached");
  Require(input.Classes is not null&&input.Candidates is not null&&input.Classes.Count<=200&&input.Candidates.Count<=2000,"input_limit");
  Require(input.Classes!.All(c=>c is not null&&c.ClassId>0&&c.AvailableCapacity is >=0 and <=1000&&c.Formula is not null),"invalid_classes");
  Require(input.Classes.Select(c=>c.ClassId).Distinct().Count()==input.Classes.Count,"duplicate_classes");
  foreach(var room in input.Classes) {
   Require(calculator.Validate(room.Formula).IsValid,"invalid_formula_definition");
   if(room.Eligibility is {} e) Require(e.SubjectId>0&&e.MinimumScore>=0&&e.MaximumScore<=1000&&e.MinimumScore<e.MaximumScore&&e.MinimumRequiredScore>=e.MinimumScore&&e.MinimumRequiredScore<=e.MaximumScore&&new[]{e.MinimumScore,e.MaximumScore,e.MinimumRequiredScore}.All(x=>decimal.Round(x,4)==x),"invalid_class_eligibility");
  }
  var classIds=input.Classes.Select(c=>c.ClassId).ToHashSet();
  var policy=input.TiePolicy;
  Require(policy is not null&&policy.Version=="ScoreMathBulgarianGradeRegistration-v1"&&policy.MissingOptional=="RankBelowPresent"&&policy.OrderedCriteria is not null&&policy.OrderedCriteria.SequenceEqual(RankingPriorityComparer.Criteria),"unsupported_tie_policy");
  bool Subject(TieSubject? s,string type)=>s is not null&&s.SubjectId>0&&!string.IsNullOrWhiteSpace(s.Code)&&s.ResultType==type&&s.MinimumScore>=0&&s.MaximumScore<=1000&&s.MinimumScore<s.MaximumScore;
  Require(Subject(policy!.Mathematics,"ExamScore")&&Subject(policy.Bulgarian,"ExamScore")&&policy.Mathematics.SubjectId!=policy.Bulgarian.SubjectId,"invalid_exam_tie_configuration");
  Require(policy.GradeSubjects is not null&&policy.GradeSubjects.Count==input.Classes.Count&&policy.GradeSubjects.All(g=>g is not null&&classIds.Contains(g.ClassId)&&Subject(g.Subject,"Grade"))&&policy.GradeSubjects.Select(g=>g.ClassId).Distinct().Count()==input.Classes.Count,"invalid_grade_tie_configuration");
  var candidates=input.Candidates!;
  Require(candidates.All(c=>c is not null&&c.ApplicationId>0&&!string.IsNullOrWhiteSpace(c.IdentitySubjectId)&&c.RegistrationNumber>0&&c.ApplicationRevision>0&&c.SubmissionRevision>0&&c.Status=="Approved"&&c.ApprovedUtc<=input.CapturedUtc&&c.ApprovedUtc!=default),"unapproved_or_invalid_candidate");
  Require(candidates.Select(c=>c.ApplicationId).Distinct().Count()==candidates.Count&&candidates.Select(c=>c.RegistrationNumber).Distinct().Count()==candidates.Count&&candidates.Select(c=>c.IdentitySubjectId).Distinct().Count()==candidates.Count,"duplicate_candidates");
  Require(candidates.Sum(c=>c.Preferences?.Count??0)<=20000,"preference_limit");
  foreach(var candidate in candidates)
  {
   Require(candidate.Results is not null&&candidate.Results.All(x=>x is not null&&x.SubjectId>0)&&candidate.Results.Select(x=>x.SubjectId).Distinct().Count()==candidate.Results.Count,"invalid_results");
   Require(candidate.Preferences is not null&&candidate.Preferences.Count is >0 and <=100&&candidate.Preferences.All(p=>p is not null&&classIds.Contains(p.ClassId)),"invalid_preferences");
   Require(candidate.Preferences!.Select(x=>x.ClassId).Distinct().Count()==candidate.Preferences.Count&&candidate.Preferences.OrderBy(x=>x.Position).Select(x=>x.Position).SequenceEqual(Enumerable.Range(1,candidate.Preferences.Count)),"duplicate_or_unordered_preferences");
  }
 }
}
