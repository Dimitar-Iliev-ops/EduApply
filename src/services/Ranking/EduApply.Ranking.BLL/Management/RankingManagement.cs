using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EduApply.Ranking.BLL.Execution;
using EduApply.Ranking.BLL.RankingInputs;
using EduApply.Ranking.DAL.Execution;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Ranking.BLL.Management;
public sealed class RankingManagement(IRequestActor actor,RankingStore store,IRankingSnapshotClient source,IRankingEngine engine,TimeProvider time) : IRankingManagement
{
 public async Task<RankingValidationResponse> ValidateAsync(RankingRequest request,CancellationToken ct)
 {
  actor.RequireRole("Administrator");Request(request);await Acquire(request.CampaignId,ct);
  try {
   if(await store.PublishedAsync(request.CampaignId,ct)) return new(false,null,null,0,0,0,["campaign_already_published"]);
   try {
    var snapshot=await source.CreateAsync(request,ct);var input=ReadRequested(snapshot,request);var calculated=engine.Calculate(input,ct);
    return new(true,snapshot.SnapshotId,snapshot.Sha256,input.Candidates.Count,input.Classes.Sum(x=>x.AvailableCapacity),calculated.Scores.Count(x=>x.Calculation.IsEligible),[]);
   }
   catch(RankingDataException ex) {return new(false,null,null,0,0,0,[ex.Code]);}
   catch(ApiFailureException ex) when(ex.Status is 400 or 409) {return new(false,null,null,0,0,0,[ex.Code]);}
  } finally {await store.ReleaseAsync(request.CampaignId);}
 }
 public async Task<RankingRunResponse> ExecuteAsync(RankingRequest request,CancellationToken ct)
 {
  actor.RequireRole("Administrator");Request(request);await Acquire(request.CampaignId,ct);
  try {
   await store.RecoverInterruptedAsync(request.CampaignId,time.GetUtcNow(),actor.SubjectId,ct);
   var hash=Hash(JsonSerializer.Serialize(request with {TieBreak=request.TieBreak with {GradeSubjects=request.TieBreak.GradeSubjects.OrderBy(x=>x.ClassId).ToArray()}}));
   var existing=await store.RequestAsync(request.RequestId,ct);
   if(existing is not null) {if(existing.RequestHash!=hash) throw Conflict("ranking_request_conflict");return Map(existing);}
   if(await store.PublishedAsync(request.CampaignId,ct)) throw Conflict("campaign_already_published");
   var run=new RankingRun {Id=Guid.NewGuid(),RequestId=request.RequestId,RequestHash=hash,CampaignId=request.CampaignId,StageId=request.StageId,
    Version=await store.VersionAsync(request.CampaignId,request.StageId,ct),AdministratorId=actor.SubjectId,CreatedUtc=time.GetUtcNow()};
   await store.StartAsync(run,ct);
   try {
    var envelope=await source.CreateAsync(request,ct);var input=ReadRequested(envelope,request);var result=engine.Calculate(input,ct);
    await store.CompleteAsync(run.Id,new RankingInputSnapshot {Id=Guid.NewGuid(),RunId=run.Id,SourceSnapshotId=envelope.SnapshotId,SourceVersion=envelope.Version,Sha256=envelope.Sha256,PayloadJson=envelope.PayloadJson,CapturedUtc=input.CapturedUtc},
     input.Candidates.Select(c=>new RankingCandidateSnapshot {RunId=run.Id,ApplicationId=c.ApplicationId,IdentitySubjectId=c.IdentitySubjectId,RegistrationNumber=c.RegistrationNumber,InputJson=JsonSerializer.Serialize(c)}).ToArray(),
     input.Classes.Select(c=>new RankingClassSnapshot {RunId=run.Id,ClassId=c.ClassId,Name=c.Name,AvailableCapacity=c.AvailableCapacity,InputJson=JsonSerializer.Serialize(c)}).ToArray(),
     result.Scores.Select(s=>new CalculatedScore {RunId=run.Id,ApplicationId=s.ApplicationId,ClassId=s.ClassId,PreferencePosition=s.Position,Score=s.Score,Mathematics=s.Mathematics,Bulgarian=s.Bulgarian,Grade=s.Grade,IsEligible=s.Calculation.IsEligible,BreakdownJson=JsonSerializer.Serialize(s.Calculation)}).ToArray(),
     result.Outcomes.Select(o=>new RankingResult {RunId=run.Id,ApplicationId=o.ApplicationId,ClassId=o.ClassId,PreferencePosition=o.PreferencePosition,Reason=o.Reason}).ToArray(),
     time.GetUtcNow(),JsonSerializer.Serialize(new {result.ProposalCount,result.DisplacementCount}),ct);
   }
   catch(Exception ex) when(ex is not OutOfMemoryException) {
    var code=ex is RankingDataException data?data.Code:ex is ApiFailureException api?api.Code:ex is OperationCanceledException?"execution_cancelled":"execution_failed";
    await store.FailAsync(run.Id,time.GetUtcNow(),code);
   }
   return Map((await store.FindAsync(run.Id,CancellationToken.None))!);
  }
  catch(RankingConflictException) {throw Conflict("ranking_execution_conflict");}
  finally {await store.ReleaseAsync(request.CampaignId);}
 }
 public async Task<RankingRunResponse> PublishAsync(Guid id,PublishRankingRequest request,CancellationToken ct)
 {
  actor.RequireRole("Administrator");var before=await Find(id,ct);byte[] version;
  try {version=Convert.FromBase64String(request.RowVersion);if(version.Length!=8) throw new FormatException();} catch(Exception ex) when(ex is FormatException or ArgumentNullException) {throw new ApiFailureException(400,"invalid_row_version","Use the current eight-byte ranking rowVersion.");}
  await Acquire(before.CampaignId,ct);
  try {
   var run=await Find(id,ct);if(run.Status=="Published") return Map(run);
   if(run.Status!="Completed") throw Conflict("ranking_not_completed");
   var snapshot=await store.InputAsync(id,ct)??throw Conflict("ranking_snapshot_missing");var input=RankingSnapshotReader.Read(new(snapshot.SourceSnapshotId,snapshot.SourceVersion,snapshot.Sha256,snapshot.PayloadJson));
   if(time.GetUtcNow()<input.PublicationNotBeforeUtc) throw Conflict("publication_not_available");
   var replay=engine.Calculate(input,ct);var results=await store.AllResultsAsync(id,ct);var scores=await store.ScoresAsync(id,input.Candidates.Select(x=>x.ApplicationId).ToArray(),ct);
   var expectedScores=replay.Scores.ToDictionary(x=>(x.ApplicationId,x.ClassId));
   if(!results.OrderBy(x=>x.ApplicationId).Select(x=>new RankingOutcome(x.ApplicationId,x.ClassId,x.PreferencePosition,x.Reason)).SequenceEqual(replay.Outcomes.OrderBy(x=>x.ApplicationId))
    ||scores.Count!=expectedScores.Count||scores.Any(s=>!expectedScores.TryGetValue((s.ApplicationId,s.ClassId),out var r)||r.Score!=s.Score||r.Position!=s.PreferencePosition||r.Mathematics!=s.Mathematics||r.Bulgarian!=s.Bulgarian||r.Grade!=s.Grade||r.Calculation.IsEligible!=s.IsEligible||JsonSerializer.Serialize(r.Calculation)!=s.BreakdownJson)) throw Conflict("ranking_replay_mismatch");
   await store.PublishAsync(id,actor.SubjectId,time.GetUtcNow(),version,ct);return Map((await Find(id,ct)));
  }
  catch(RankingConflictException) {throw Conflict("ranking_publication_conflict");}
  catch(RankingDataException) {throw Conflict("ranking_replay_mismatch");}
  finally {await store.ReleaseAsync(before.CampaignId);}
 }
 public async Task<PageResponse<RankingRunResponse>> ListAsync(RankingQuery q,CancellationToken ct)
 {actor.RequireRole("Administrator");Query(q);var page=await store.RunsAsync(new(q.Page,q.PageSize,q.CampaignId,q.StageId,q.Status),ct);return new(page.Items.Select(Map).ToArray(),q.Page,q.PageSize,page.Total);}
 public async Task<RankingDetailsResponse> DetailsAsync(Guid id,CancellationToken ct)
 {actor.RequireRole("Administrator");var run=await Find(id,ct);var snapshot=await store.InputAsync(id,ct);var log=await store.LogsAsync(id,ct);return new(Map(run),snapshot?.SourceSnapshotId,snapshot?.Sha256,snapshot is null?null:RankingSnapshotReader.Read(new(snapshot.SourceSnapshotId,snapshot.SourceVersion,snapshot.Sha256,snapshot.PayloadJson)),log.Select(x=>new ExecutionLogResponse(x.CreatedUtc,x.Event,x.ActorId,x.DetailsJson)).ToArray());}
 public async Task<PageResponse<RankingResultResponse>> ResultsAsync(Guid id,RankingResultsQuery q,CancellationToken ct)
 {
  actor.RequireRole("Administrator");_ = await Find(id,ct);Page(q.Page,q.PageSize);
  if(q.ClassIds.Length>200 || q.ClassIds.Any(id=>id<=0) || q.ClassId is <=0||q.RegistrationNumber is <=0||q.PreferencePosition is <1 or >100||q.MinimumAssignedScore is <0 or >1000000) throw new ApiFailureException(400,"invalid_result_filter","Use valid class, preference, registration and score filters.");
  var results=await store.ResultsAsync(id,new(q.Page,q.PageSize,q.ClassId,q.Assigned,q.RegistrationNumber,q.PreferencePosition,q.MinimumAssignedScore,q.ClassIds.Distinct().ToArray()),ct);
  return new(await ResultRows(id,results.Items,ct),q.Page,q.PageSize,results.Total);
 }
 public async Task<IReadOnlyList<RankingClassResponse>> ClassesAsync(Guid id,CancellationToken ct)
 {actor.RequireRole("Administrator");_ = await Find(id,ct);return await ClassRows(id,await store.AllResultsAsync(id,ct),ct);}
 public async Task<RankingStatisticsResponse> StatisticsAsync(Guid id,CancellationToken ct)
 {
  actor.RequireRole("Administrator");var run=await Find(id,ct);if(run.Status is not ("Completed" or "Published")) throw Conflict("ranking_not_completed");
  var results=await store.AllResultsAsync(id,ct);var classes=await ClassRows(id,results,ct);var assigned=results.Count(x=>x.ClassId.HasValue);
  return new(results.Count,classes.Sum(x=>x.AvailableCapacity),assigned,results.Count-assigned,classes,results.GroupBy(x=>x.PreferencePosition).OrderBy(x=>x.Key).Select(g=>new PreferenceAssignmentCount(g.Key,g.Count())).ToArray());
 }
 public async Task<PageResponse<PublishedOutcomeResponse>> MineAsync(RankingQuery q,CancellationToken ct)
 {
  actor.RequireRole("Candidate");Query(q);if(q.Status is not null||q.StageId.HasValue) throw new ApiFailureException(400,"invalid_own_results_filter","Use campaign and pagination filters for own published outcomes.");
  var page=await store.MineAsync(actor.SubjectId,q.Page,q.PageSize,q.CampaignId,ct);var output=new List<PublishedOutcomeResponse>();
  foreach(var run in page.Items) {
   var candidate=await store.MineCandidateAsync(run.Id,actor.SubjectId,ct);var result=(await store.ResultsAsync(run.Id,new(1,1,null,null,candidate.RegistrationNumber,null,null),ct)).Items;
   var snapshot=(await store.InputAsync(run.Id,ct))!;var input=RankingSnapshotReader.Read(new(snapshot.SourceSnapshotId,snapshot.SourceVersion,snapshot.Sha256,snapshot.PayloadJson));
   output.Add(new(run.Id,run.CampaignId,run.StageId,run.Version,run.PublishedUtc!.Value,input.TiePolicy,(await ResultRows(run.Id,result,ct)).Single()));
  }
  return new(output,q.Page,q.PageSize,page.Total);
 }
 private async Task<IReadOnlyList<RankingResultResponse>> ResultRows(Guid id,IReadOnlyList<RankingResult> results,CancellationToken ct)
 {
  var ids=results.Select(x=>x.ApplicationId).ToArray();var candidates=(await store.CandidatesAsync(id,ids,ct)).ToDictionary(x=>x.ApplicationId);
  var classes=(await store.ClassesAsync(id,ct)).ToDictionary(x=>x.ClassId);var scores=(await store.ScoresAsync(id,ids,ct)).ToLookup(x=>x.ApplicationId);
  return results.Select(r=>new RankingResultResponse(r.ApplicationId,candidates[r.ApplicationId].RegistrationNumber,r.ClassId,r.ClassId.HasValue?classes[r.ClassId.Value].Name:null,r.PreferencePosition,r.Reason,
   scores[r.ApplicationId].Select(s=>new CalculatedScoreResponse(s.ClassId,s.PreferencePosition,s.Score,s.IsEligible,s.Mathematics,s.Bulgarian,s.Grade,JsonSerializer.Deserialize<Scoring.ScoreCalculationResult>(s.BreakdownJson)!)).ToArray())).ToArray();
 }
 private async Task<IReadOnlyList<RankingClassResponse>> ClassRows(Guid id,IReadOnlyList<RankingResult> results,CancellationToken ct)
 {
  var classes=await store.ClassesAsync(id,ct);var assignedByClass=results.Where(x=>x.ClassId.HasValue).ToLookup(x=>x.ClassId!.Value);var ranges=(await store.RangesAsync(id,ct)).ToDictionary(x=>x.ClassId);
  return classes.Select(c=>new RankingClassResponse(c.ClassId,c.Name,c.AvailableCapacity,assignedByClass[c.ClassId].Count(),c.AvailableCapacity-assignedByClass[c.ClassId].Count(),ranges.GetValueOrDefault(c.ClassId)?.Minimum,ranges.GetValueOrDefault(c.ClassId)?.Maximum,JsonSerializer.Deserialize<RankingClassInput>(c.InputJson)!)).ToArray();
 }
 private async Task<RankingRun> Find(Guid id,CancellationToken ct)=>await store.FindAsync(id,ct)??throw new ApiFailureException(404,"ranking_not_found","The ranking run was not found.");
 private async Task Acquire(int campaign,CancellationToken ct) {try {await store.AcquireAsync(campaign,ct);} catch(RankingConflictException) {throw Conflict("ranking_execution_conflict");} catch(RankingPersistenceUnavailableException) {throw new ApiFailureException(503,"ranking_database_unavailable","Ranking storage is not configured.");}}
 private RankingInput ReadRequested(RankingSnapshotEnvelope envelope,RankingRequest request) {var input=RankingSnapshotReader.Read(envelope);if(time.GetUtcNow()<input.RankingAvailableUtc||input.CapturedUtc>time.GetUtcNow().AddSeconds(5)) throw new RankingDataException("ranking_time_not_reached");if(input.CampaignId!=request.CampaignId||input.StageId!=request.StageId||input.TiePolicy.Mathematics?.SubjectId!=request.TieBreak.MathematicsSubjectId||input.TiePolicy.Bulgarian?.SubjectId!=request.TieBreak.BulgarianSubjectId||!input.TiePolicy.GradeSubjects.OrderBy(x=>x.ClassId).Select(x=>new GradeTieRequest(x.ClassId,x.Subject.SubjectId)).SequenceEqual(request.TieBreak.GradeSubjects.OrderBy(x=>x.ClassId))) throw new RankingDataException("snapshot_identity_mismatch");return input;}
 private static RankingRunResponse Map(RankingRun r)=>new(r.Id,r.CampaignId,r.StageId,r.Version,r.Status,r.AdministratorId,r.CreatedUtc,r.StartedUtc,r.CompletedUtc,r.PublishedUtc,r.PublishedBy,r.FailureCode,Convert.ToBase64String(r.RowVersion));
 private static string Hash(string value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
 private static ApiFailureException Conflict(string code)=>new(409,code,"Ranking state changed or does not permit this operation. Inspect readiness/history and reload before retrying.");
 private static void Request(RankingRequest r) {if(r is null||r.CampaignId<=0||r.StageId<=0||r.RequestId==Guid.Empty||r.TieBreak is null||r.TieBreak.MathematicsSubjectId<=0||r.TieBreak.BulgarianSubjectId<=0||r.TieBreak.GradeSubjects is null||r.TieBreak.GradeSubjects.Count>200||r.TieBreak.GradeSubjects.Any(g=>g is null||g.ClassId<=0||g.SubjectId<=0)) throw new ApiFailureException(400,"invalid_ranking_request","Provide campaign/stage/request IDs and configured Mathematics, Bulgarian and per-class grade subject IDs.");}
 private static void Page(int page,int size) {if(page<1||size is <1 or >100) throw new ApiFailureException(400,"invalid_pagination","Use a positive page and pageSize from 1 to 100.");}
 private static void Query(RankingQuery q) {Page(q.Page,q.PageSize);if(q.CampaignId is <=0||q.StageId is <=0||q.Status is not (null or "Pending" or "Running" or "Completed" or "Failed" or "Published")) throw new ApiFailureException(400,"invalid_ranking_filter","Use valid campaign/stage/status filters.");}
}
