using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EduApply.Admission.BLL.Administration;
using EduApply.Admission.BLL.Reviews;
using EduApply.Admission.BLL.Scoring;
using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Configuration;
using EduApply.Admission.DAL.Ranking;
using EduApply.Admission.DAL.Reviews;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.RankingInputs;
public sealed class RankingSourceSnapshots(IRequestActor actor,RankingSourceStore source,CandidateApplicationStore applications,
 SubmissionEvidence evidence,ConfigurationUnitOfWork unit,StageSchedule schedule,TimeProvider time) : IRankingSourceSnapshots
{
 public async Task<RankingSnapshotEnvelope> CreateAsync(RankingRequest request,CancellationToken ct)
 {
  actor.RequireScope("admission.ranking.snapshot");
  if(request is null||request.RequestId==Guid.Empty||request.CampaignId<=0||request.StageId<=0||request.TieBreak is null||request.TieBreak.GradeSubjects is null||request.TieBreak.GradeSubjects.Any(x=>x is null)) throw Bad("invalid_ranking_request");
  var hash=Hash(JsonSerializer.Serialize(request with {TieBreak=request.TieBreak with {GradeSubjects=request.TieBreak.GradeSubjects.OrderBy(x=>x.ClassId).ToArray()}}));
  try {var result=await unit.WriteAsync(async ()=>{
   var previous=await source.ExistingAsync(request.RequestId,ct);
   if(previous is not null) {if(previous.RequestHash!=hash) throw Conflict("snapshot_request_conflict");return previous;}
   var stage=await source.StageAsync(request.StageId,ct)??throw new ApiFailureException(404,"stage_not_found","The stage was not found.");
   if(stage.CampaignId!=request.CampaignId) throw Bad("stage_campaign_mismatch");
   if(stage.Sequence!=1) throw Conflict("subsequent_stage_not_supported");
   if(stage.Campaign.ConfigurationLockedUtc is null||!schedule.Window(stage,stage.Campaign.Status==CampaignStatus.Active).CanRank) throw Conflict("ranking_not_available");
   var classIds=await source.ClassesAsync(request.CampaignId,ct);
   if(classIds.Count>200) throw Conflict("ranking_input_limit");
   var rooms=await applications.ClassesAsync(classIds,ct);
   if(rooms.Any(c=>!c.School.IsActive||!c.Program.IsActive||!c.ScoreFormula.IsActive||c.ScoreFormula.Components.Any(x=>!x.Subject.IsActive))) throw Conflict("inactive_ranking_configuration");
   var tie=request.TieBreak;
   if(tie.MathematicsSubjectId==tie.BulgarianSubjectId||tie.GradeSubjects.Count!=rooms.Count||tie.GradeSubjects.Select(x=>x.ClassId).Distinct().Count()!=rooms.Count||tie.GradeSubjects.Any(x=>!classIds.Contains(x.ClassId))) throw Bad("invalid_tie_configuration");
   var subjects=await applications.SubjectsAsync(tie.GradeSubjects.Select(x=>x.SubjectId).Append(tie.MathematicsSubjectId).Append(tie.BulgarianSubjectId).Distinct().ToArray(),ct);
   TieSubject Subject(int id,ResultType type) {
    var s=subjects.SingleOrDefault(x=>x.Id==id&&x.IsActive&&x.ResultType==type)??throw Bad("invalid_tie_subject");
    return new(s.Id,s.Code,s.ResultType.ToString(),s.MinimumScore,s.MaximumScore);
   }
   var policy=new RankingTiePolicy {Mathematics=Subject(tie.MathematicsSubjectId,ResultType.ExamScore),Bulgarian=Subject(tie.BulgarianSubjectId,ResultType.ExamScore),
    GradeSubjects=tie.GradeSubjects.OrderBy(x=>x.ClassId).Select(x=>new ClassGradeTie(x.ClassId,Subject(x.SubjectId,ResultType.Grade))).ToArray()};
   var candidates=new List<RankingCandidateInput>();
   foreach(var app in await source.ApprovedAsync(request.CampaignId,request.StageId,ct))
   {
    var review=app.Reviews.SingleOrDefault(x=>x.SubmissionRevision==app.SubmissionRevision&&x.Status==ReviewStatus.Completed&&x.Decision==ReviewDecision.Approved);
    if(review is null) continue; // An unsupported raw Approved flag is not an approval.
    var saved=SubmissionEvidence.Read(app).Payload;
    if((await evidence.ValidateAsync(app,saved,ct)).Count>0) throw Conflict("approved_submission_inconsistent");
    foreach(var document in saved.Documents) _=await evidence.DocumentAsync(app,document.Id,null,ct);
    candidates.Add(new(app.Id,app.CandidateProfile.IdentitySubjectId,app.RegistrationNumber,app.Revision,app.SubmissionRevision,"Approved",review.CompletedUtc!.Value,
     saved.ExamResults.OrderBy(x=>x.SubjectId).Select(x=>new ScoreInput(x.SubjectId,x.Score)).ToArray(),
     saved.Preferences.OrderBy(x=>x.Position).Select(x=>new RankingPreferenceInput(x.ClassId,x.Position,x.ScoreFormulaId,x.FormulaVersion)).ToArray()));
   }
   if(candidates.Count>2000||candidates.Sum(c=>c.Preferences.Count)>20000) throw Conflict("ranking_input_limit");
   var input=new RankingInput {CampaignId=request.CampaignId,StageId=request.StageId,StageSequence=stage.Sequence,CampaignName=stage.Campaign.Name,StageName=stage.Name,
    ApplicationsOpenUtc=stage.ApplicationsOpenUtc,ApplicationsCloseUtc=stage.ApplicationsCloseUtc,ReviewOpenUtc=stage.ReviewOpenUtc,CorrectionDeadlineUtc=stage.CorrectionDeadlineUtc,ReviewCloseUtc=stage.ReviewCloseUtc,
    CapturedUtc=time.GetUtcNow(),RankingAvailableUtc=stage.RankingAvailableUtc,PublicationNotBeforeUtc=stage.PublicationNotBeforeUtc,TiePolicy=policy,
    Classes=rooms.OrderBy(c=>c.Id).Select(c=>new RankingClassInput(c.Id,c.Name,c.Capacity,ScoreFormulaMapper.Definition(c.ScoreFormula),
     c.EligibilitySubject is null?null:new ScoreEligibilityDefinition(c.EligibilitySubject.Id,c.EligibilitySubject.Code,c.EligibilitySubject.MinimumScore,c.EligibilitySubject.MaximumScore,c.MinimumEligibilityScore!.Value))).ToArray(),Candidates=candidates};
   var json=JsonSerializer.Serialize(input);if(Encoding.UTF8.GetByteCount(json)>20*1024*1024) throw Conflict("ranking_input_limit");
   var snapshot=new AdmissionRankingSnapshot {Id=Guid.NewGuid(),RequestId=request.RequestId,CampaignId=request.CampaignId,StageId=request.StageId,CreatedUtc=input.CapturedUtc,RequestHash=hash,PayloadJson=json,Sha256=Hash(json)};
   source.Add(snapshot);return snapshot;
  },s=>new AuditLog {ActorId="ranking",Operation="RankingSnapshotCreatedOrReplayed",ResourceType="RankingInputSnapshot",ResourceId=s.Id.ToString(),CreatedUtc=time.GetUtcNow(),ChangeInformation="{}",CorrelationId="internal-snapshot"},ct);return Envelope(result);}
  catch(ConfigurationConflictException) {throw Conflict("snapshot_conflict");}
 }
 public async Task<RankingSnapshotEnvelope> GetAsync(Guid id,CancellationToken ct)
 {actor.RequireScope("admission.ranking.snapshot");return Envelope(await source.GetAsync(id,ct)??throw new ApiFailureException(404,"snapshot_not_found","The snapshot was not found."));}
 private static RankingSnapshotEnvelope Envelope(AdmissionRankingSnapshot value)=>new(value.Id,value.Version,value.Sha256,value.PayloadJson);
 private static string Hash(string value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
 private static ApiFailureException Bad(string code)=>new(400,code,"Use valid stage, subject and per-class tie configuration.");
 private static ApiFailureException Conflict(string code)=>new(409,code,"Ranking requires a consistent approved first-stage snapshot after ranking availability; later stages need an enrollment/reservation policy.");
}
