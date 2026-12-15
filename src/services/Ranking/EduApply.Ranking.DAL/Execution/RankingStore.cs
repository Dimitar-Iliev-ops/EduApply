using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace EduApply.Ranking.DAL.Execution;
public sealed class RankingStore(RankingDbContext db)
{
 public async Task AcquireAsync(int campaign,CancellationToken ct)
 {
  if(!db.Database.IsSqlServer()) throw new RankingPersistenceUnavailableException();
  await db.Database.OpenConnectionAsync(ct);
  var result=new SqlParameter("@result",SqlDbType.Int) {Direction=ParameterDirection.Output};
  var resource=new SqlParameter("@resource","EduApply.Ranking.Campaign."+campaign);
  await db.Database.ExecuteSqlRawAsync("EXEC @result=sys.sp_getapplock @Resource=@resource,@LockMode='Exclusive',@LockOwner='Session',@LockTimeout=0;",[result,resource],ct);
  if((int)result.Value<0) {await db.Database.CloseConnectionAsync();throw new RankingConflictException();}
 }
 public async Task ReleaseAsync(int campaign)
 {
  try {await db.Database.ExecuteSqlRawAsync("EXEC sys.sp_releaseapplock @Resource=@resource,@LockOwner='Session';",[new SqlParameter("@resource","EduApply.Ranking.Campaign."+campaign)],CancellationToken.None);}
  finally {await db.Database.CloseConnectionAsync();}
 }
 public Task<RankingRun?> FindAsync(Guid id,CancellationToken ct)=>db.Runs.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);
 public Task<RankingRun?> RequestAsync(Guid id,CancellationToken ct)=>db.Runs.AsNoTracking().SingleOrDefaultAsync(x=>x.RequestId==id,ct);
 public Task<bool> PublishedAsync(int campaign,CancellationToken ct)=>db.Runs.AnyAsync(x=>x.CampaignId==campaign&&x.Status=="Published",ct);
 public async Task<int> VersionAsync(int campaign,int stage,CancellationToken ct)=>(await db.Runs.Where(x=>x.CampaignId==campaign&&x.StageId==stage).Select(x=>(int?)x.Version).MaxAsync(ct)??0)+1;
 public async Task RecoverInterruptedAsync(int campaign,DateTimeOffset now,string actor,CancellationToken ct)
 {
  foreach(var run in await db.Runs.Where(x=>x.CampaignId==campaign&&(x.Status=="Pending"||x.Status=="Running")).ToListAsync(ct))
  {run.Status="Failed";run.CompletedUtc=now;run.FailureCode="execution_interrupted";db.ExecutionLogs.Add(Log(run.Id,now,"Failed",actor,"{\"code\":\"execution_interrupted\"}"));}
  await db.SaveChangesAsync(ct);db.ChangeTracker.Clear();
 }
 public async Task StartAsync(RankingRun run,CancellationToken ct)
 {
  db.Runs.Add(run);db.ExecutionLogs.Add(Log(run.Id,run.CreatedUtc,"Pending",run.AdministratorId));await db.SaveChangesAsync(ct);
  run.Status="Running";run.StartedUtc=run.CreatedUtc;db.ExecutionLogs.Add(Log(run.Id,run.CreatedUtc,"Running",run.AdministratorId));await db.SaveChangesAsync(ct);
  db.ChangeTracker.Clear();
 }
 public async Task CompleteAsync(Guid id,RankingInputSnapshot input,IReadOnlyList<RankingCandidateSnapshot> candidates,IReadOnlyList<RankingClassSnapshot> classes,
  IReadOnlyList<CalculatedScore> scores,IReadOnlyList<RankingResult> results,DateTimeOffset now,string details,CancellationToken ct)
 {
  await using var tx=await db.Database.BeginTransactionAsync(ct);
  var run=await db.Runs.SingleAsync(x=>x.Id==id,ct);if(run.Status!="Running") throw new RankingConflictException();
  db.InputSnapshots.Add(input);db.Candidates.AddRange(candidates);db.Classes.AddRange(classes);db.Scores.AddRange(scores);db.Results.AddRange(results);
  run.Status="Completed";run.CompletedUtc=now;db.ExecutionLogs.Add(Log(id,now,"Completed",run.AdministratorId,details));
  await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);db.ChangeTracker.Clear();
 }
 public async Task FailAsync(Guid id,DateTimeOffset now,string code)
 {
  db.ChangeTracker.Clear();var run=await db.Runs.SingleAsync(x=>x.Id==id);
  if(run.Status is "Completed" or "Published") return;
  run.Status="Failed";run.FailureCode=code;run.CompletedUtc=now;db.ExecutionLogs.Add(Log(id,now,"Failed",run.AdministratorId,System.Text.Json.JsonSerializer.Serialize(new {code})));
  await db.SaveChangesAsync();db.ChangeTracker.Clear();
 }
 public async Task PublishAsync(Guid id,string actor,DateTimeOffset now,byte[] expected,CancellationToken ct)
 {
  await using var tx=await db.Database.BeginTransactionAsync(ct);
  var run=await db.Runs.SingleAsync(x=>x.Id==id,ct);
  if(run.Status!="Completed"||!run.RowVersion.SequenceEqual(expected)||await db.Runs.AnyAsync(x=>x.CampaignId==run.CampaignId&&x.Status=="Published",ct)
   ||await db.Runs.AnyAsync(x=>x.CampaignId==run.CampaignId&&x.StageId==run.StageId&&x.Version>run.Version&&x.Status=="Completed",ct)) throw new RankingConflictException();
  run.Status="Published";run.PublishedBy=actor;run.PublishedUtc=now;db.ExecutionLogs.Add(Log(id,now,"Published",actor));
  await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);db.ChangeTracker.Clear();
 }
 public Task<RankingInputSnapshot?> InputAsync(Guid id,CancellationToken ct)=>db.InputSnapshots.AsNoTracking().SingleOrDefaultAsync(x=>x.RunId==id,ct);
 public Task<List<RankingExecutionLog>> LogsAsync(Guid id,CancellationToken ct)=>db.ExecutionLogs.AsNoTracking().Where(x=>x.RunId==id).OrderBy(x=>x.Id).ToListAsync(ct);
 public Task<List<RankingClassSnapshot>> ClassesAsync(Guid id,CancellationToken ct)=>db.Classes.AsNoTracking().Where(x=>x.RunId==id).OrderBy(x=>x.ClassId).ToListAsync(ct);
 public Task<List<CalculatedScore>> ScoresAsync(Guid id,IReadOnlyList<int> apps,CancellationToken ct)=>db.Scores.AsNoTracking().Where(x=>x.RunId==id&&apps.Contains(x.ApplicationId)).OrderBy(x=>x.ApplicationId).ThenBy(x=>x.PreferencePosition).ToListAsync(ct);
 public Task<List<RankingCandidateSnapshot>> CandidatesAsync(Guid id,IReadOnlyList<int> apps,CancellationToken ct)=>db.Candidates.AsNoTracking().Where(x=>x.RunId==id&&apps.Contains(x.ApplicationId)).ToListAsync(ct);
 public Task<List<ClassScoreRange>> RangesAsync(Guid id,CancellationToken ct)=>db.Scores.AsNoTracking().Where(x=>x.RunId==id&&x.IsEligible).GroupBy(x=>x.ClassId).Select(g=>new ClassScoreRange(g.Key,g.Min(x=>x.Score),g.Max(x=>x.Score))).ToListAsync(ct);
 public Task<List<RankingResult>> AllResultsAsync(Guid id,CancellationToken ct)=>db.Results.AsNoTracking().Where(x=>x.RunId==id).ToListAsync(ct);
 public async Task<(IReadOnlyList<RankingRun> Items,long Total)> RunsAsync(RankingRunFilter f,CancellationToken ct)
 {
  var q=db.Runs.AsNoTracking().Where(x=>(!f.CampaignId.HasValue||x.CampaignId==f.CampaignId)&&(!f.StageId.HasValue||x.StageId==f.StageId)&&(f.Status==null||x.Status==f.Status));
  var count=await q.LongCountAsync(ct);long offset=((long)f.Page-1)*f.PageSize;
  return(offset>int.MaxValue?[]:await q.OrderByDescending(x=>x.CreatedUtc).ThenBy(x=>x.Id).Skip((int)offset).Take(f.PageSize).ToListAsync(ct),count);
 }
 public async Task<(IReadOnlyList<RankingResult> Items,long Total)> ResultsAsync(Guid id,RankingResultFilter f,CancellationToken ct)
 {
  var q=db.Results.AsNoTracking().Where(x=>x.RunId==id&&(!f.ClassId.HasValue||x.ClassId==f.ClassId)&&(!f.Assigned.HasValue||(x.ClassId!=null)==f.Assigned)
   &&(!f.PreferencePosition.HasValue||x.PreferencePosition==f.PreferencePosition)
   &&(!f.RegistrationNumber.HasValue||db.Candidates.Any(c=>c.RunId==id&&c.ApplicationId==x.ApplicationId&&c.RegistrationNumber==f.RegistrationNumber))
   &&(!f.MinimumAssignedScore.HasValue||db.Scores.Any(s=>s.RunId==id&&s.ApplicationId==x.ApplicationId&&s.ClassId==x.ClassId&&s.Score>=f.MinimumAssignedScore)));
  if (f.ClassIds is { Length: > 0 } ids) q=q.Where(row=>row.ClassId.HasValue && ids.Contains(row.ClassId.Value));
  var count=await q.LongCountAsync(ct);long offset=((long)f.Page-1)*f.PageSize;
  return(offset>int.MaxValue?[]:await q.OrderBy(x=>x.ApplicationId).Skip((int)offset).Take(f.PageSize).ToListAsync(ct),count);
 }
 public async Task<(IReadOnlyList<RankingRun> Items,long Total)> MineAsync(string subject,int page,int size,int? campaign,CancellationToken ct)
 {
  var q=db.Runs.AsNoTracking().Where(r=>r.Status=="Published"&&(!campaign.HasValue||r.CampaignId==campaign)&&db.Candidates.Any(c=>c.RunId==r.Id&&c.IdentitySubjectId==subject));
  var count=await q.LongCountAsync(ct);long offset=((long)page-1)*size;
  return(offset>int.MaxValue?[]:await q.OrderByDescending(x=>x.PublishedUtc).ThenBy(x=>x.Id).Skip((int)offset).Take(size).ToListAsync(ct),count);
 }
 public Task<RankingCandidateSnapshot> MineCandidateAsync(Guid id,string subject,CancellationToken ct)=>db.Candidates.AsNoTracking().SingleAsync(x=>x.RunId==id&&x.IdentitySubjectId==subject,ct);
 private static RankingExecutionLog Log(Guid id,DateTimeOffset now,string evt,string actor,string details="{}")=>new() {RunId=id,CreatedUtc=now,Event=evt,ActorId=actor,DetailsJson=details};
}
