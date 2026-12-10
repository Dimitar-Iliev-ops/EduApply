using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduApply.Ranking.BLL.RankingInputs;
using EduApply.Ranking.DAL;
using EduApply.Ranking.DAL.Execution;
using EduApply.Admission.DAL.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Integration.Tests;
public sealed class RankingWorkflowTests(RankingWorkflowFixture rankingFixture) : CandidateWorkflowDriver(rankingFixture),IClassFixture<RankingWorkflowFixture>
{
 private RankingDbContext RankingDb()=>new(new DbContextOptionsBuilder<RankingDbContext>().UseSqlServer(fixture.RankingConnection).Options);
 private async Task<HttpClient> Admin()
 {
  using var login=fixture.Browser();var token=await AuthenticationFixture.AccessAsync(login,"admin@example.test","Synthetic-Admin-Password123!");
  var client=fixture.Ranking.CreateClient(new() {BaseAddress=new Uri("https://localhost")});client.DefaultRequestHeaders.Authorization=new("Bearer",token);return client;
 }
 private async Task<HttpClient> Reviewer()
 {
  using var admin=fixture.Browser();await AuthenticationFixture.AccessAsync(admin,"admin@example.test","Synthetic-Admin-Password123!");
  var email=Tag()+"@example.test";const string password="Synthetic-Ranking-Reviewer-123!";
  await Body(await admin.PostAsJsonAsync("/api/admin/users/commission",new {firstName="Ranking",lastName="Reviewer",email,password}),HttpStatusCode.Created);
  using var login=fixture.Browser();var token=await AuthenticationFixture.AccessAsync(login,email,password);
  var client=fixture.Admission.CreateClient(new() {BaseAddress=new Uri("https://localhost")});client.DefaultRequestHeaders.Authorization=new("Bearer",token);return client;
 }
 private async Task<RankingScenario> Scenario(int count=2,bool approve=true,bool specialized=false)
 {
  fixture.AdmissionClock.Now=Open;var graph=await Graph();int bg;
  await using(var db=Db()) {
   var subject=new ExamSubject {Code=Tag(),Name="Bulgarian exam",MinimumScore=0,MaximumScore=100,ResultType=ResultType.ExamScore};db.Subjects.Add(subject);await db.SaveChangesAsync();bg=subject.Id;
   var rooms=await db.Classes.Where(x=>x.CampaignId==graph.Campaign).ToListAsync();foreach(var room in rooms) room.Capacity=1;
   var formula=new ScoreFormula {Name="Normalized ranking class",StrategyKey="NormalizedWeightedExams",MaximumScore=100,Components=[new() {SubjectId=graph.Exam,Sequence=1,Coefficient=2},new() {SubjectId=graph.Grade,Sequence=2,Coefficient=1}]};
   db.Formulas.Add(formula);rooms.Single(x=>x.Id==graph.Classes[1]).ScoreFormula=formula;
   if(specialized) {var entrance=new ScoreFormula {Name="Qualifying entrance",StrategyKey="SpecializedProgram",MaximumScore=100,EntranceSubjectId=graph.Exam,MinimumEntranceScore=90,Components=[new() {SubjectId=graph.Exam,Sequence=1,Coefficient=1}]};db.Formulas.Add(entrance);rooms.Single(x=>x.Id==graph.Classes[0]).ScoreFormula=entrance;}
   await db.SaveChangesAsync();
  }
  var clients=new List<HttpClient>();var apps=new List<JsonElement>();
  for(var i=0;i<count;i++) {var client=await Candidate();clients.Add(client);var app=await Complete(client,graph);apps.Add(await Submit(client,app));}
  if(approve) {
   fixture.AdmissionClock.Now=Open.AddDays(1);using var member=await Reviewer();
   foreach(var app in apps) {
    var started=await Body(await member.PostAsJsonAsync("/api/commission/applications/"+Id(app)+"/start-review",new {rowVersion=Version(app)}));
    await Body(await member.PostAsJsonAsync("/api/commission/applications/"+Id(app)+"/approve",new {rowVersion=Version(started),reviewRowVersion=started.GetProperty("reviews")[0].GetProperty("rowVersion").GetString(),comment="Verified synthetic ranking evidence."}));
   }
  }
  fixture.AdmissionClock.Now=Open.AddDays(4);return new(graph,bg,clients,apps);
 }
 private static RankingRequest Request(RankingScenario s,Guid? id=null)=>new() {CampaignId=s.Graph.Campaign,StageId=s.Graph.Stage,RequestId=id??Guid.NewGuid(),TieBreak=new() {MathematicsSubjectId=s.Graph.Exam,BulgarianSubjectId=s.Bulgarian,GradeSubjects=s.Graph.Classes.Select(x=>new GradeTieRequest(x,s.Graph.Grade)).ToArray()}};
 private static Guid RunId(JsonElement run)=>run.GetProperty("id").GetGuid();
 private static string RunPath(JsonElement run)=>"/api/rankings/"+RunId(run);
 private HttpClient CandidateRanking(HttpClient candidate) {var client=fixture.Ranking.CreateClient(new() {BaseAddress=new Uri("https://localhost")});client.DefaultRequestHeaders.Authorization=candidate.DefaultRequestHeaders.Authorization;return client;}

 [SqlServerFact] public async Task RealRegistrationApprovalExecuteInspectPublishAndOwnOutcomesPersistAcrossContexts()
 {
  using var s=await Scenario(3);using var admin=await Admin();var request=Request(s);
  var ready=await Body(await admin.PostAsJsonAsync("/api/rankings/validate",request));Assert.True(ready.GetProperty("isReady").GetBoolean());Assert.Equal(3,ready.GetProperty("eligibleCandidateCount").GetInt32());
  var run=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",request));Assert.Equal("Completed",run.GetProperty("status").GetString());
  var details=await Body(await admin.GetAsync(RunPath(run)));Assert.Equal(3,details.GetProperty("preservedInput").GetProperty("candidates").GetArrayLength());Assert.Equal(ready.GetProperty("sourceHash").GetString(),details.GetProperty("sourceHash").GetString());
  var results=await Body(await admin.GetAsync(RunPath(run)+"/results?pageSize=1"));Assert.Equal(3,results.GetProperty("totalCount").GetInt64());Assert.Single(results.GetProperty("items").EnumerateArray());
  Assert.Equal(2,results.GetProperty("items")[0].GetProperty("scores").GetArrayLength());Assert.Equal(90.87m,results.GetProperty("items")[0].GetProperty("scores")[0].GetProperty("score").GetDecimal());
  var statistics=await Body(await admin.GetAsync(RunPath(run)+"/statistics"));Assert.Equal(2,statistics.GetProperty("assignedCount").GetInt32());Assert.Equal(1,statistics.GetProperty("unassignedCount").GetInt32());
  var classes=await Body(await admin.GetAsync(RunPath(run)+"/classes"));Assert.All(classes.EnumerateArray(),c=>Assert.Equal(1,c.GetProperty("assignedCount").GetInt32()));
  var filtered=await Body(await admin.GetAsync(RunPath(run)+"/results?assigned=false"));Assert.Equal(1,filtered.GetProperty("totalCount").GetInt64());
  using var own=CandidateRanking(s.Candidates[0]);Assert.Empty((await Body(await own.GetAsync("/api/rankings/me"))).GetProperty("items").EnumerateArray());
  Assert.Equal(HttpStatusCode.Forbidden,(await own.GetAsync(RunPath(run)+"/results")).StatusCode);
  Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(RunPath(run)+"/publish",new {rowVersion=run.GetProperty("rowVersion").GetString()})).StatusCode);
  fixture.AdmissionClock.Now=Open.AddDays(5);var published=await Body(await admin.PostAsJsonAsync(RunPath(run)+"/publish",new {rowVersion=run.GetProperty("rowVersion").GetString()}));Assert.Equal("Published",published.GetProperty("status").GetString());
  var mine=await Body(await own.GetAsync("/api/rankings/me"));var result=mine.GetProperty("items")[0].GetProperty("result");Assert.Equal(Id(s.Applications[0]),result.GetProperty("applicationId").GetInt32());Assert.Equal(1,mine.GetProperty("totalCount").GetInt64());
  using var stranger=await Candidate();using var strangerRanking=CandidateRanking(stranger);Assert.Empty((await Body(await strangerRanking.GetAsync("/api/rankings/me"))).GetProperty("items").EnumerateArray());
  await using var db=RankingDb();Assert.Equal(3,await db.Candidates.CountAsync(x=>x.RunId==RunId(run)));Assert.Equal(6,await db.Scores.CountAsync(x=>x.RunId==RunId(run)));Assert.Equal(3,await db.Results.CountAsync(x=>x.RunId==RunId(run)));Assert.Equal("Published",(await db.Runs.SingleAsync(x=>x.Id==RunId(run))).Status);
  Assert.Contains(await db.ExecutionLogs.Where(x=>x.RunId==RunId(run)).Select(x=>x.Event).ToListAsync(),x=>x=="Published");
 }
 [SqlServerFact] public async Task RepeatedCommandsAreIdempotentNewRequestsVersionRunsAndOnlyLatestCompletedPublishes()
 {
  using var s=await Scenario(1);using var admin=await Admin();var request=Request(s);var first=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",request));
  var repeat=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",request));Assert.Equal(RunId(first),RunId(repeat));
  var second=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s)));Assert.Equal(2,second.GetProperty("version").GetInt32());Assert.NotEqual(RunId(first),RunId(second));
  var conflict=request with {TieBreak=request.TieBreak with {MathematicsSubjectId=s.Bulgarian}};Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync("/api/rankings/execute",conflict)).StatusCode);
  fixture.AdmissionClock.Now=Open.AddDays(5);Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(RunPath(first)+"/publish",new {rowVersion=first.GetProperty("rowVersion").GetString()})).StatusCode);
  await Body(await admin.PostAsJsonAsync(RunPath(second)+"/publish",new {rowVersion=second.GetProperty("rowVersion").GetString()}));Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s))).StatusCode);
  await using var db=RankingDb();Assert.Equal(2,await db.Runs.CountAsync(x=>x.CampaignId==s.Graph.Campaign));Assert.Equal(2,await db.InputSnapshots.CountAsync(x=>db.Runs.Any(r=>r.Id==x.RunId&&r.CampaignId==s.Graph.Campaign)));
 }
 [SqlServerFact] public async Task RealSessionLockRejectsConcurrentExecutionsAndReleasesAfterCompletion()
 {
  using var s=await Scenario(1);using var admin=await Admin();fixture.SnapshotFault="Pause";fixture.SnapshotEntered=new(TaskCreationOptions.RunContinuationsAsynchronously);fixture.ReleaseSnapshot=new(TaskCreationOptions.RunContinuationsAsynchronously);
  try {
   var executing=admin.PostAsJsonAsync("/api/rankings/execute",Request(s));await fixture.SnapshotEntered.Task.WaitAsync(TimeSpan.FromSeconds(15));
   Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s))).StatusCode);
   fixture.ReleaseSnapshot.TrySetResult();Assert.Equal("Completed",(await Body(await executing)).GetProperty("status").GetString());
  } finally {fixture.ReleaseSnapshot.TrySetResult();fixture.SnapshotFault=null;}
  Assert.Equal("Completed",(await Body(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s)))).GetProperty("status").GetString());
 }
 [SqlServerFact] public async Task FailedCompletionRollsBackEverySnapshotScoreAndAssignmentButKeepsFailedHistory()
 {
  using var s=await Scenario(1);using var admin=await Admin();fixture.CorruptRankingResult=true;
  JsonElement failed;try {failed=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s)));}finally {fixture.CorruptRankingResult=false;}
  Assert.Equal("Failed",failed.GetProperty("status").GetString());await using var db=RankingDb();var id=RunId(failed);
  Assert.Equal(0,await db.InputSnapshots.CountAsync(x=>x.RunId==id));Assert.Equal(0,await db.Candidates.CountAsync(x=>x.RunId==id));Assert.Equal(0,await db.Classes.CountAsync(x=>x.RunId==id));Assert.Equal(0,await db.Scores.CountAsync(x=>x.RunId==id));Assert.Equal(0,await db.Results.CountAsync(x=>x.RunId==id));
  Assert.Contains(await db.ExecutionLogs.Where(x=>x.RunId==id).Select(x=>x.Event).ToListAsync(),x=>x=="Failed");Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(RunPath(failed)+"/publish",new {rowVersion=failed.GetProperty("rowVersion").GetString()})).StatusCode);
  Assert.Equal("Completed",(await Body(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s)))).GetProperty("status").GetString());
 }
 [SqlServerTheory][InlineData("BadHash")][InlineData("Unavailable")]
 public async Task InvalidOrUnavailableSourceIsNotReplacedByLiveQueries(string fault)
 {
  using var s=await Scenario(1);using var admin=await Admin();fixture.SnapshotFault=fault;
  try {var failed=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s)));Assert.Equal("Failed",failed.GetProperty("status").GetString());Assert.Equal(fault=="BadHash"?"snapshot_hash_mismatch":"ranking_source_unavailable",failed.GetProperty("failureCode").GetString());}
  finally {fixture.SnapshotFault=null;}
 }
 [SqlServerFact] public async Task SubmittedAndUnsupportedApprovedFlagsAreExcludedAndEmptyRankingPersists()
 {
  using var s=await Scenario(2,approve:false);await using(var admission=Db()) {var app=await admission.Applications.FindAsync(Id(s.Applications[0]));app!.Status=EduApply.Admission.DAL.Applications.ApplicationStatus.Approved;await admission.SaveChangesAsync();}
  using var admin=await Admin();var run=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s)));Assert.Equal("Completed",run.GetProperty("status").GetString());
  Assert.Equal(0,(await Body(await admin.GetAsync(RunPath(run)+"/statistics"))).GetProperty("eligibleCandidateCount").GetInt32());
 }
 [SqlServerFact] public async Task SubsequentStageAndEarlyRankingFailExplicitlyAndCannotReleaseOccupiedPlaces()
 {
  using var s=await Scenario(1);using var admin=await Admin();fixture.AdmissionClock.Now=Open.AddDays(3);
  var ready=await Body(await admin.PostAsJsonAsync("/api/rankings/validate",Request(s)));Assert.False(ready.GetProperty("isReady").GetBoolean());
  fixture.AdmissionClock.Now=Open.AddDays(4);int later;
  await using(var db=Db()) {var stage=new AdmissionStage {CampaignId=s.Graph.Campaign,Name="Unsupported later stage",Sequence=2,ApplicationsOpenUtc=Open.AddDays(6),ApplicationsCloseUtc=Open.AddDays(7),ReviewOpenUtc=Open.AddDays(7),CorrectionDeadlineUtc=Open.AddDays(8),ReviewCloseUtc=Open.AddDays(9),RankingAvailableUtc=Open.AddDays(10),PublicationNotBeforeUtc=Open.AddDays(11)};db.Stages.Add(stage);await db.SaveChangesAsync();later=stage.Id;}
  fixture.AdmissionClock.Now=Open.AddDays(10);var failed=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s) with {StageId=later}));Assert.Equal("Failed",failed.GetProperty("status").GetString());
  Assert.Equal("ranking_source_not_ready",failed.GetProperty("failureCode").GetString());
 }
 [SqlServerFact] public async Task PublicationUsesFrozenInputsAndRejectsStaleVersionsAndEvidenceUpdates()
 {
  using var s=await Scenario(1);using var admin=await Admin();var run=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s)));var before=await Body(await admin.GetAsync(RunPath(run)));
  await using(var db=Db()) {var formula=new ScoreFormula {Name="Later unused formula",StrategyKey="WeightedExams",MaximumScore=100,Components=[new() {SubjectId=s.Graph.Exam,Sequence=1,Coefficient=1}]};db.Formulas.Add(formula);await db.SaveChangesAsync();}
  Assert.Equal(before.GetProperty("sourceHash").GetString(),(await Body(await admin.GetAsync(RunPath(run)))).GetProperty("sourceHash").GetString());
  fixture.AdmissionClock.Now=Open.AddDays(5);Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(RunPath(run)+"/publish",new {rowVersion=Convert.ToBase64String(new byte[8])})).StatusCode);
  await Body(await admin.PostAsJsonAsync(RunPath(run)+"/publish",new {rowVersion=run.GetProperty("rowVersion").GetString()}));
  await using var ranking=RankingDb();var score=await ranking.Scores.FirstAsync(x=>x.RunId==RunId(run));score.Score=999;await Assert.ThrowsAsync<InvalidOperationException>(()=>ranking.SaveChangesAsync());
 }
 [SqlServerFact] public async Task UserRolesAndInternalScopesCannotBypassRankingOwnershipAndReadiness()
 {
  using var s=await Scenario(1);using var candidate=CandidateRanking(s.Candidates[0]);using var admin=await Admin();using var reviewer=await Reviewer();using var reviewerRanking=CandidateRanking(reviewer);
  Assert.Equal(HttpStatusCode.Forbidden,(await candidate.PostAsJsonAsync("/api/rankings/execute",Request(s))).StatusCode);Assert.Equal(HttpStatusCode.Forbidden,(await reviewerRanking.GetAsync("/api/rankings")).StatusCode);Assert.Equal(HttpStatusCode.Forbidden,(await admin.GetAsync("/api/rankings/me")).StatusCode);
  using var direct=fixture.Admission.CreateClient(new() {BaseAddress=new Uri("https://localhost")});direct.DefaultRequestHeaders.Authorization=new("Bearer",fixture.EligibilityToken);Assert.Equal(HttpStatusCode.Forbidden,(await direct.PostAsJsonAsync("/internal/v1/ranking-inputs",Request(s))).StatusCode);
  direct.DefaultRequestHeaders.Authorization=new("Bearer",fixture.SnapshotToken);var snapshot=await Body(await direct.PostAsJsonAsync("/internal/v1/ranking-inputs",Request(s)));Assert.NotNull(snapshot.GetProperty("sha256").GetString());
  Assert.Equal(HttpStatusCode.BadRequest,(await admin.GetAsync("/api/rankings?page=0")).StatusCode);Assert.Empty((await Body(await admin.GetAsync("/api/rankings?page=2147483647"))).GetProperty("items").EnumerateArray());
 }
 [SqlServerFact] public async Task InterruptedWorkerIsRecoveredOnlyAfterTakingItsDatabaseLease()
 {
  using var s=await Scenario(1);using var admin=await Admin();Guid oldId=Guid.NewGuid();
  using(var scope=fixture.Ranking.Services.CreateScope()) {
   var store=scope.ServiceProvider.GetRequiredService<RankingStore>();await store.AcquireAsync(s.Graph.Campaign,CancellationToken.None);
   try {await store.StartAsync(new RankingRun {Id=oldId,CampaignId=s.Graph.Campaign,StageId=s.Graph.Stage,Version=1,RequestId=Guid.NewGuid(),RequestHash=new string('A',64),AdministratorId="synthetic-interrupted-worker",CreatedUtc=fixture.AdmissionClock.Now},CancellationToken.None);} finally {await store.ReleaseAsync(s.Graph.Campaign);}
  }
  var run=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s)));Assert.Equal(2,run.GetProperty("version").GetInt32());
  await using var db=RankingDb();var interrupted=await db.Runs.SingleAsync(x=>x.Id==oldId);Assert.Equal("Failed",interrupted.Status);Assert.Equal("execution_interrupted",interrupted.FailureCode);Assert.Null(interrupted.PublishedUtc);
 }
 [SqlServerFact] public async Task PublicationReplaysPreservedInputsAndDetectsOutOfBandResultTampering()
 {
  using var s=await Scenario(1);using var admin=await Admin();var run=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s)));var id=RunId(run);
  await using(var db=RankingDb()) await db.Scores.Where(x=>x.RunId==id).ExecuteUpdateAsync(set=>set.SetProperty(x=>x.Score,x=>x.Score+1));
  fixture.AdmissionClock.Now=Open.AddDays(5);var rejected=await Body(await admin.PostAsJsonAsync(RunPath(run)+"/publish",new {rowVersion=run.GetProperty("rowVersion").GetString()}),HttpStatusCode.Conflict);Assert.Equal("ranking_replay_mismatch",rejected.GetProperty("code").GetString());
  using var own=CandidateRanking(s.Candidates[0]);Assert.Empty((await Body(await own.GetAsync("/api/rankings/me"))).GetProperty("items").EnumerateArray());
  await using var check=RankingDb();Assert.Equal("Completed",(await check.Runs.SingleAsync(x=>x.Id==id)).Status);Assert.False(await check.ExecutionLogs.AnyAsync(x=>x.RunId==id&&x.Event=="Published"));
 }
 [SqlServerFact] public async Task LaterSourceCorruptionCannotRewriteSnapshotsOrPublishedHistoricalScores()
 {
  using var s=await Scenario(1);using var admin=await Admin();var request=Request(s);var run=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",request));var old=await Body(await admin.GetAsync(RunPath(run)+"/results"));
  // Deliberate out-of-band source corruption; production APIs forbid editing a locked assignment.
  await using(var admission=Db()) {var room=await admission.Classes.Include(x=>x.ScoreFormula).ThenInclude(x=>x.Components).SingleAsync(x=>x.Id==s.Graph.Classes[0]);room.ScoreFormula.Components.First().Coefficient=2;await admission.SaveChangesAsync();}
  var failed=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s)));Assert.Equal("Failed",failed.GetProperty("status").GetString());
  fixture.AdmissionClock.Now=Open.AddDays(5);await Body(await admin.PostAsJsonAsync(RunPath(run)+"/publish",new {rowVersion=run.GetProperty("rowVersion").GetString()}));
  var preserved=await Body(await admin.GetAsync(RunPath(run)+"/results"));Assert.Equal(old.GetRawText(),preserved.GetRawText());
  await using var admissionCheck=Db();var snapshot=await admissionCheck.Set<EduApply.Admission.DAL.Ranking.AdmissionRankingSnapshot>().SingleAsync(x=>x.RequestId==request.RequestId);snapshot.PayloadJson="{}";await Assert.ThrowsAsync<InvalidOperationException>(()=>admissionCheck.SaveChangesAsync());
 }

 [SqlServerFact] public async Task ApprovedApplicantSkipsIneligibleEntrancePreferenceAndReceivesNextEligibleClass()
 {
  using var s=await Scenario(1,specialized:true);using var admin=await Admin();var run=await Body(await admin.PostAsJsonAsync("/api/rankings/execute",Request(s)));Assert.Equal("Completed",run.GetProperty("status").GetString());
  var results=await Body(await admin.GetAsync(RunPath(run)+"/results"));var result=results.GetProperty("items")[0];Assert.Equal(s.Graph.Classes[1],result.GetProperty("classId").GetInt32());Assert.Equal(2,result.GetProperty("preferencePosition").GetInt32());
  var scores=result.GetProperty("scores");Assert.False(scores[0].GetProperty("isEligible").GetBoolean());Assert.Equal(85.12m,scores[0].GetProperty("score").GetDecimal());Assert.Equal("entrance_minimum_not_met",scores[0].GetProperty("calculation").GetProperty("issues")[0].GetProperty("code").GetString());Assert.True(scores[1].GetProperty("isEligible").GetBoolean());Assert.Equal(88.00m,scores[1].GetProperty("score").GetDecimal());
 }

}
