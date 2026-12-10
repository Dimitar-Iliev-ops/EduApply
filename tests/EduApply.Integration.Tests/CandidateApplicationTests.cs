using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EduApply.Admission.BLL.Candidates;
using EduApply.Admission.DAL;
using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Integration.Tests;

public sealed class CandidateApplicationTests : IClassFixture<AuthenticationFixture>
{
    private readonly AuthenticationFixture fixture;
    private static readonly DateTimeOffset Open = new(2027,1,1,0,0,0,TimeSpan.Zero);
    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.7\nSynthetic private integration fixture\n%%EOF\n");
    public CandidateApplicationTests(AuthenticationFixture fixture) { this.fixture=fixture; fixture.AdmissionClock.Now=Open; }
    private AdmissionDbContext Db() => new(new DbContextOptionsBuilder<AdmissionDbContext>().UseSqlServer(fixture.AdmissionConnection).Options);
    private static string Tag() => Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
    private static int Id(JsonElement app) => app.GetProperty("application").GetProperty("id").GetInt32();
    private static string Version(JsonElement app) => app.GetProperty("application").GetProperty("rowVersion").GetString()!;
    private static string Root(int id) => "/api/applications/"+id;
    private static async Task<JsonElement> Body(HttpResponseMessage response,HttpStatusCode expected=HttpStatusCode.OK)
    {
        var text=await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode==expected,$"Expected {expected}; received {response.StatusCode}: {text}");
        using var json=JsonDocument.Parse(text); return json.RootElement.Clone();
    }
    private async Task<HttpClient> Candidate()
    {
        using var browser=fixture.Browser(); await AuthenticationFixture.CsrfAsync(browser);
        var email=Tag()+"@example.test"; const string password="Synthetic-Candidate-Phase06-123!";
        await Body(await browser.PostAsJsonAsync("/api/auth/register",new { firstName="Candidate",lastName="Fixture",email,password,confirmPassword=password }),HttpStatusCode.Created);
        var token=await AuthenticationFixture.AccessAsync(browser,email,password);
        var client=fixture.Admission.CreateClient(new() { BaseAddress=new Uri("https://localhost") });
        client.DefaultRequestHeaders.Authorization=new("Bearer",token); return client;
    }
    // Test setup seeds valid configuration only; all candidate behavior uses real Identity + Admission HTTP and SQL.
    private async Task<(int Campaign,int Stage,int Exam,int Grade,int[] Classes)> Graph()
    {
        var tag=Tag(); await using var db=Db();
        var campaign=new AdmissionCampaign { Name="Candidate fixture "+tag,AcademicYearStart=2027,Status=CampaignStatus.Active,ConfigurationLockedUtc=Open.AddDays(-1) };
        var school=new School { Code=tag,Name="Fixture school",City="Sofia" };
        var program=new EducationalProgram { School=school,Code=tag,Name="Fixture program" };
        var exam=new ExamSubject { Code=tag+"E",Name="Configured exam",MinimumScore=0,MaximumScore=100,ResultType=ResultType.ExamScore };
        var grade=new ExamSubject { Code=tag+"G",Name="Configured grade",MinimumScore=2,MaximumScore=6,ResultType=ResultType.Grade };
        var formula=new ScoreFormula { Name="Fixture formula",StrategyKey="WeightedExams",MaximumScore=200,
            Components=[new() { Subject=exam,Sequence=1,Coefficient=1 },new() { Subject=grade,Sequence=2,Coefficient=1 }] };
        var stage=new AdmissionStage { Campaign=campaign,Name="Round 1",Sequence=1,ApplicationsOpenUtc=Open,ApplicationsCloseUtc=Open.AddDays(1),
            ReviewOpenUtc=Open.AddDays(1),CorrectionDeadlineUtc=Open.AddDays(2),ReviewCloseUtc=Open.AddDays(3),RankingAvailableUtc=Open.AddDays(4),PublicationNotBeforeUtc=Open.AddDays(5) };
        var classes=Enumerable.Range(1,2).Select(n=>new SchoolClass { Campaign=campaign,School=school,Program=program,ScoreFormula=formula,Code=tag+n,Name="Class "+n,Capacity=26,EligibilitySubject=exam,MinimumEligibilityScore=50 }).ToArray();
        db.Stages.Add(stage); db.Classes.AddRange(classes); await db.SaveChangesAsync();
        return(campaign.Id,stage.Id,exam.Id,grade.Id,classes.Select(x=>x.Id).ToArray());
    }
    private static async Task<JsonElement> Create(HttpClient client,int campaign,int stage) => await Body(await client.PostAsJsonAsync("/api/applications",new { campaignId=campaign,stageId=stage }),HttpStatusCode.Created);
    private static async Task<JsonElement> Get(HttpClient client,int id) => await Body(await client.GetAsync(Root(id)));
    private static async Task<JsonElement> Upload(HttpClient client,JsonElement app,string category="EducationCertificate",string name="certificate.pdf",string mime="application/pdf",byte[]? content=null,HttpStatusCode expected=HttpStatusCode.OK)
    {
        using var form=new MultipartFormDataContent(); form.Add(new StringContent(Version(app)),"rowVersion"); form.Add(new StringContent(category),"category");
        var file=new ByteArrayContent(content??Pdf); file.Headers.ContentType=new(mime); form.Add(file,"file",name);
        return await Body(await client.PostAsync(Root(Id(app))+"/documents",form),expected);
    }
    private static async Task<JsonElement> Profile(HttpClient client)
    {
        var profile=await Body(await client.GetAsync("/api/candidates/me"));
        return await Body(await client.PutAsJsonAsync("/api/candidates/me",new { dateOfBirth="2012-06-15",city="Sofia",addressLine="Synthetic address",rowVersion=profile.GetProperty("rowVersion").GetString() }));
    }
    private async Task<JsonElement> Complete(HttpClient client,(int Campaign,int Stage,int Exam,int Grade,int[] Classes) graph)
    {
        await Profile(client); var app=await Create(client,graph.Campaign,graph.Stage); var path=Root(Id(app));
        app=await Body(await client.PutAsJsonAsync(path,new { previousSchoolName="Previous fixture school",rowVersion=Version(app) }));
        app=await Body(await client.PutAsJsonAsync(path+"/exam-results",new { rowVersion=Version(app),results=new[] { new { subjectId=graph.Exam,score=85.1234m },new { subjectId=graph.Grade,score=5.75m } } }));
        app=await Body(await client.PutAsJsonAsync(path+"/preferences",new { rowVersion=Version(app),classIds=graph.Classes }));
        return await Upload(client,app);
    }
    private static async Task<JsonElement> Submit(HttpClient client,JsonElement app,bool resubmit=false,Guid? key=null,HttpStatusCode expected=HttpStatusCode.OK) =>
        await Body(await client.PostAsJsonAsync(Root(Id(app))+(resubmit?"/resubmit":"/submit"),new { rowVersion=Version(app),requestId=key??Guid.NewGuid() }),expected);

    [SqlServerFact]
    public async Task CompleteWorkflowPersistsSnapshotAndIsIdempotent()
    {
        using var client=await Candidate(); var graph=await Graph(); var app=await Complete(client,graph); var id=Id(app);
        var validation=await Body(await client.GetAsync(Root(id)+"/validation")); Assert.True(validation.GetProperty("canSubmitNow").GetBoolean());
        var key=Guid.NewGuid(); var submitted=await Submit(client,app,key:key);
        Assert.Equal("Submitted",submitted.GetProperty("application").GetProperty("status").GetString());
        Assert.Equal(1,submitted.GetProperty("application").GetProperty("submissionRevision").GetInt32());
        Assert.Equal("Sofia",submitted.GetProperty("lastSubmission").GetProperty("payload").GetProperty("personalInformation").GetProperty("city").GetString());
        var replay=await Submit(client,app,key:key); Assert.Equal(Version(submitted),Version(replay));
        await Submit(client,submitted,key:key,expected:HttpStatusCode.Conflict);
        var mine=await Body(await client.GetAsync("/api/applications/me")); Assert.Equal(1,mine.GetProperty("totalCount").GetInt64());
        await using var db=Db(); var persisted=await db.Applications.SingleAsync(x=>x.Id==id);
        Assert.True(persisted.RegistrationNumber>0); Assert.Equal(2,await db.ExamResults.CountAsync(x=>x.ApplicationId==id));
        Assert.Equal(1,await db.SubmissionSnapshots.CountAsync(x=>x.ApplicationId==id));
        Assert.Equal(2,await db.ApplicationStatusHistory.CountAsync(x=>x.ApplicationId==id));
        Assert.Equal(2,await db.ApplicationPreferences.CountAsync(x=>x.ApplicationId==id));
        Assert.Equal(1,await db.ApplicationDocuments.CountAsync(x=>x.ApplicationId==id));
        persisted.RegistrationNumber++; await Assert.ThrowsAsync<InvalidOperationException>(()=>db.SaveChangesAsync());
    }
    [SqlServerFact]
    public async Task ProfileIsIdempotentOwnedValidatedAndNeverAcceptsIdentityOverrides()
    {
        using var a=await Candidate(); using var b=await Candidate();
        var before=await Body(await a.GetAsync("/api/candidates/me")); var again=await Body(await a.GetAsync("/api/candidates/me"));
        var other=await Body(await b.GetAsync("/api/candidates/me")); Assert.Equal(before.GetRawText(),again.GetRawText()); Assert.NotEqual(before.GetProperty("id").GetInt32(),other.GetProperty("id").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest,(await a.PutAsJsonAsync("/api/candidates/me",new { dateOfBirth="2099-01-01",city="Sofia",addressLine="A",rowVersion=before.GetProperty("rowVersion").GetString() })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await a.PutAsJsonAsync("/api/candidates/me",new { subjectId=other.GetProperty("subjectId").GetString(),dateOfBirth="2012-01-01",city="Sofia",addressLine="A",rowVersion=before.GetProperty("rowVersion").GetString() })).StatusCode);
        var updated=await Profile(a); Assert.Equal(before.GetProperty("subjectId").GetString(),updated.GetProperty("subjectId").GetString());
        Assert.Equal(HttpStatusCode.Conflict,(await a.PutAsJsonAsync("/api/candidates/me",new { dateOfBirth="2012-01-01",city="Other",addressLine="A",rowVersion=before.GetProperty("rowVersion").GetString() })).StatusCode);
    }
    [SqlServerFact]
    public async Task ConcurrentDuplicateCreationAndUpdatesHaveOneWinner()
    {
        using var client=await Candidate(); var graph=await Graph();
        var attempts=await Task.WhenAll(Enumerable.Range(0,2).Select(_=>client.PostAsJsonAsync("/api/applications",new { campaignId=graph.Campaign,stageId=graph.Stage })));
        Assert.Single(attempts,x=>x.StatusCode==HttpStatusCode.Created); Assert.Single(attempts,x=>x.StatusCode==HttpStatusCode.Conflict);
        var app=await Body(attempts.Single(x=>x.StatusCode==HttpStatusCode.Created),HttpStatusCode.Created);
        var edits=await Task.WhenAll(Enumerable.Range(0,2).Select(n=>client.PutAsJsonAsync(Root(Id(app)),new { previousSchoolName="School "+n,rowVersion=Version(app) })));
        Assert.Single(edits,x=>x.StatusCode==HttpStatusCode.OK); Assert.Single(edits,x=>x.StatusCode==HttpStatusCode.Conflict);
        await using var db=Db(); Assert.Equal(1,await db.Applications.CountAsync(x=>x.CampaignId==graph.Campaign));
    }
    [SqlServerFact]
    public async Task PreferencesReorderAtomicallyAndRejectForeignDuplicateOrInactiveClasses()
    {
        using var client=await Candidate(); var graph=await Graph(); var other=await Graph(); var app=await Create(client,graph.Campaign,graph.Stage); var path=Root(Id(app))+"/preferences";
        foreach(var ids in new[] { new[] { graph.Classes[0],graph.Classes[0] },new[] { other.Classes[0] },new[] { int.MaxValue } })
            Assert.Equal(HttpStatusCode.BadRequest,(await client.PutAsJsonAsync(path,new { rowVersion=Version(app),classIds=ids })).StatusCode);
        app=await Body(await client.PutAsJsonAsync(path,new { rowVersion=Version(app),classIds=graph.Classes }));
        app=await Body(await client.PutAsJsonAsync(path,new { rowVersion=Version(app),classIds=graph.Classes.Reverse() }));
        Assert.Equal(graph.Classes.Reverse(),app.GetProperty("preferences").EnumerateArray().Select(x=>x.GetProperty("classId").GetInt32()));
        Assert.Equal(new[] {1,2},app.GetProperty("preferences").EnumerateArray().Select(x=>x.GetProperty("position").GetInt32()));
        var stale=Version(app); app=await Body(await client.PutAsJsonAsync(path,new { rowVersion=stale,classIds=new[] {graph.Classes[0]} }));
        Assert.Equal(HttpStatusCode.Conflict,(await client.PutAsJsonAsync(path,new { rowVersion=stale,classIds=graph.Classes })).StatusCode);
        await using(var db=Db()) { var c=await db.Classes.FindAsync(graph.Classes[1]); c!.IsActive=false; await db.SaveChangesAsync(); }
        Assert.Equal(HttpStatusCode.BadRequest,(await client.PutAsJsonAsync(path,new { rowVersion=Version(app),classIds=graph.Classes })).StatusCode);
        Assert.Single((await Get(client,Id(app))).GetProperty("preferences").EnumerateArray());
    }
    [SqlServerFact]
    public async Task ConfiguredExamAndGradeRangesPrecisionAndCompletenessAreEnforced()
    {
        using var client=await Candidate(); var graph=await Graph(); var app=await Create(client,graph.Campaign,graph.Stage); var path=Root(Id(app))+"/exam-results";
        foreach(var results in new[] { new[] {new {subjectId=graph.Exam,score=101m}},new[] {new {subjectId=graph.Grade,score=1.99m}},new[] {new {subjectId=graph.Exam,score=85.12345m}},new[] {new {subjectId=int.MaxValue,score=50m}},new[] {new {subjectId=graph.Exam,score=50m},new {subjectId=graph.Exam,score=60m}} })
            Assert.Equal(HttpStatusCode.BadRequest,(await client.PutAsJsonAsync(path,new {rowVersion=Version(app),results})).StatusCode);
        app=await Body(await client.PutAsJsonAsync(Root(Id(app))+"/preferences",new {rowVersion=Version(app),classIds=graph.Classes}));
        app=await Body(await client.PutAsJsonAsync(path,new {rowVersion=Version(app),results=new[]{new {subjectId=graph.Exam,score=49m}}}));
        var validation=await Body(await client.GetAsync(Root(Id(app))+"/validation"));
        var codes=validation.GetProperty("issues").EnumerateArray().Select(x=>x.GetProperty("code").GetString()).ToArray();
        Assert.Contains("required_result_missing",codes); Assert.Contains("class_eligibility_not_met",codes); Assert.Contains("required_document_missing",codes);
        await Submit(client,app,expected:HttpStatusCode.BadRequest);
        await using var db=Db(); Assert.Equal(49m,(await db.ExamResults.SingleAsync(x=>x.ApplicationId==Id(app))).Score); Assert.Empty(await db.SubmissionSnapshots.Where(x=>x.ApplicationId==Id(app)).ToListAsync());
    }
    [SqlServerFact]
    public async Task DeadlineEdgesAndReturnedCorrectionAreServerControlled()
    {
        using var client=await Candidate(); var graph=await Graph(); fixture.AdmissionClock.Now=Open.AddTicks(-1);
        var app=await Complete(client,graph); await Submit(client,app,expected:HttpStatusCode.Conflict);
        fixture.AdmissionClock.Now=Open; var submitted=await Submit(client,app);
        // Phase 07 reviewer endpoints do not exist yet: seed their future output explicitly, not a mock candidate response.
        await using(var db=Db())
        {
            var value=await db.Applications.SingleAsync(x=>x.Id==Id(app)); value.Status=ApplicationStatus.ReturnedForCorrection; value.Revision++;
            db.ApplicationStatusHistory.Add(new() { ApplicationId=value.Id,FromStatus=ApplicationStatus.UnderReview,ToStatus=value.Status,ActorId="future-review-fixture",CreatedUtc=Open.AddDays(1),Reason="Please correct previous school",ApplicationRevision=value.Revision }); await db.SaveChangesAsync();
        }
        app=await Get(client,Id(app));
        Assert.Equal(HttpStatusCode.Conflict,(await client.PutAsJsonAsync(Root(Id(app)),new { previousSchoolName="Correction",rowVersion=Version(app) })).StatusCode);
        fixture.AdmissionClock.Now=Open.AddDays(1);
        app=await Body(await client.PutAsJsonAsync(Root(Id(app)),new { previousSchoolName="Corrected school",rowVersion=Version(app) }));
        app=await Submit(client,app,resubmit:true); Assert.Equal(2,app.GetProperty("application").GetProperty("submissionRevision").GetInt32());
        Assert.Equal(submitted.GetProperty("application").GetProperty("registrationNumber").GetInt64(),app.GetProperty("application").GetProperty("registrationNumber").GetInt64());
        await using(var db=Db()) { var value=await db.Applications.FindAsync(Id(app)); value!.Status=ApplicationStatus.ReturnedForCorrection; value.Revision++; await db.SaveChangesAsync(); }
        app=await Get(client,Id(app)); fixture.AdmissionClock.Now=Open.AddDays(2); await Submit(client,app,resubmit:true,expected:HttpStatusCode.Conflict);
        using var second=await Candidate(); var next=await Graph(); fixture.AdmissionClock.Now=Open;
        var draft=await Complete(second,next); fixture.AdmissionClock.Now=Open.AddDays(1); await Submit(second,draft,expected:HttpStatusCode.Conflict);
        Assert.Equal(HttpStatusCode.Conflict,(await second.PutAsJsonAsync(Root(Id(draft)),new { previousSchoolName="Late",rowVersion=Version(draft) })).StatusCode);
    }
    [SqlServerFact]
    public async Task AllCandidateOperationsEnforceOwnershipAndLockedStates()
    {
        using var owner=await Candidate(); using var intruder=await Candidate(); var graph=await Graph(); var app=await Complete(owner,graph); var path=Root(Id(app));
        var document=app.GetProperty("documents")[0].GetProperty("id").GetString();
        foreach(var suffix in new[] {"","/history","/validation","/documents/"+document}) Assert.Equal(HttpStatusCode.NotFound,(await intruder.GetAsync(path+suffix)).StatusCode);
        foreach(var state in new[] {ApplicationStatus.Submitted,ApplicationStatus.UnderReview,ApplicationStatus.Approved})
        {
            await using(var db=Db()) { var entity=await db.Applications.FindAsync(Id(app)); entity!.Status=state; entity.Revision++; await db.SaveChangesAsync(); }
            app=await Get(owner,Id(app));
            foreach(var (client,status) in new[] {(owner,HttpStatusCode.Conflict),(intruder,HttpStatusCode.NotFound)})
            {
                Assert.Equal(status,(await client.PutAsJsonAsync(path,new {previousSchoolName="Overwrite",rowVersion=Version(app)})).StatusCode);
                Assert.Equal(status,(await client.PutAsJsonAsync(path+"/exam-results",new {rowVersion=Version(app),results=Array.Empty<object>()})).StatusCode);
                Assert.Equal(status,(await client.PutAsJsonAsync(path+"/preferences",new {rowVersion=Version(app),classIds=graph.Classes})).StatusCode);
                await Upload(client,app,expected:status);
                using var delete=new HttpRequestMessage(HttpMethod.Delete,path+"/documents/"+document) {Content=JsonContent.Create(new {rowVersion=Version(app)})};
                Assert.Equal(status,(await client.SendAsync(delete)).StatusCode);
                await Submit(client,app,expected:status); await Submit(client,app,resubmit:true,expected:status);
            }
        }
        using var anonymous=fixture.Admission.CreateClient(new() {BaseAddress=new Uri("https://localhost")}); Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync(path)).StatusCode);
        using var identity=fixture.Browser(); var adminToken=await AuthenticationFixture.AccessAsync(identity,"admin@example.test","Synthetic-Admin-Password123!");
        anonymous.DefaultRequestHeaders.Authorization=new("Bearer",adminToken); Assert.Equal(HttpStatusCode.Forbidden,(await anonymous.GetAsync(path)).StatusCode);
    }
    [SqlServerFact]
    public async Task DocumentsValidateContentStayPrivateAndReconcileOnlySafeOrphans()
    {
        using var client=await Candidate(); var graph=await Graph(); var app=await Create(client,graph.Campaign,graph.Stage); var path=Root(Id(app));
        foreach(var (name,mime,bytes) in new[] {("bad.exe","application/pdf",Pdf),("../escape.pdf","application/pdf",Pdf),("bad.pdf","image/png",Pdf),("bad.pdf","application/pdf",Encoding.UTF8.GetBytes("MZbad")),("empty.pdf","application/pdf",Array.Empty<byte>()),("big.pdf","application/pdf",new byte[DocumentContentPolicy.MaximumBytes+1])})
            await Upload(client,app,name:name,mime:mime,content:bytes,expected:HttpStatusCode.BadRequest);
        await Upload(client,app,category:"Unknown",expected:HttpStatusCode.BadRequest);
        app=await Upload(client,app); var doc=app.GetProperty("documents")[0].GetProperty("id").GetGuid();
        using(var response=await client.GetAsync(path+"/documents/"+doc+"?preview=true"))
        {
            Assert.Equal(HttpStatusCode.OK,response.StatusCode); Assert.Equal(Pdf,await response.Content.ReadAsByteArrayAsync());
            Assert.Equal("inline",response.Content.Headers.ContentDisposition!.DispositionType); Assert.Contains("nosniff",response.Headers.GetValues("X-Content-Type-Options")); Assert.True(response.Headers.CacheControl!.NoStore);
        }
        await Upload(client,app,expected:HttpStatusCode.Conflict);
        var png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAusB9Wl6tscAAAAASUVORK5CYII=");
        app=await Upload(client,app,category:"SupportingDocument",name:"image.png",mime:"image/png",content:png);
        var jpeg=new byte[]{255,216,255,224,255,217}; app=await Upload(client,app,category:"SupportingDocument",name:"image.jpeg",mime:"image/jpeg",content:jpeg);
        Guid key; await using(var db=Db()) { key=(await db.ApplicationDocuments.FindAsync(doc))!.StorageKey; }
        using(var delete=new HttpRequestMessage(HttpMethod.Delete,path+"/documents/"+doc) {Content=JsonContent.Create(new {rowVersion=Version(app)})}) app=await Body(await client.SendAsync(delete));
        Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync(path+"/documents/"+doc)).StatusCode);
        var removedPath=Path.Combine(fixture.Documents,key.ToString("N")+".object"); Assert.True(File.Exists(removedPath));
        var orphan=Path.Combine(fixture.Documents,Guid.NewGuid().ToString("N")+".object"); await File.WriteAllBytesAsync(orphan,Pdf);
        File.SetLastWriteTimeUtc(orphan,Open.AddDays(-3).UtcDateTime); File.SetLastWriteTimeUtc(removedPath,Open.AddDays(-3).UtcDateTime);
        fixture.AdmissionClock.Now=Open.AddDays(3);
        using(var scope=fixture.Admission.Services.CreateScope()) Assert.True(await scope.ServiceProvider.GetRequiredService<DocumentStorageReconciler>().SweepAsync(CancellationToken.None)>=2);
        Assert.False(File.Exists(orphan)); Assert.False(File.Exists(removedPath));
        var retained=app.GetProperty("documents")[0].GetProperty("id").GetGuid();
        Guid retainedKey; await using(var db=Db()) { retainedKey=(await db.ApplicationDocuments.FindAsync(retained))!.StorageKey; }
        var retainedPath=Path.Combine(fixture.Documents,retainedKey.ToString("N")+".object"); Assert.True(File.Exists(retainedPath));
        await File.WriteAllTextAsync(retainedPath,"corrupt"); Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.GetAsync(path+"/documents/"+retained)).StatusCode);
    }
    [SqlServerFact]
    public async Task CampaignStageAndDocumentLimitsCannotBeBypassed()
    {
        using var client=await Candidate(); var graph=await Graph(); var other=await Graph();
        Assert.Equal(HttpStatusCode.BadRequest,(await client.PostAsJsonAsync("/api/applications",new {campaignId=graph.Campaign,stageId=other.Stage})).StatusCode);
        int later;
        await using(var db=Db())
        {
            var stage=new AdmissionStage {CampaignId=graph.Campaign,Name="Later stage",Sequence=2,ApplicationsOpenUtc=Open.AddDays(6),ApplicationsCloseUtc=Open.AddDays(7),ReviewOpenUtc=Open.AddDays(7),CorrectionDeadlineUtc=Open.AddDays(8),ReviewCloseUtc=Open.AddDays(9),RankingAvailableUtc=Open.AddDays(10),PublicationNotBeforeUtc=Open.AddDays(11)};
            db.Stages.Add(stage); await db.SaveChangesAsync(); later=stage.Id;
        }
        Assert.Equal(HttpStatusCode.Conflict,(await client.PostAsJsonAsync("/api/applications",new {campaignId=graph.Campaign,stageId=later})).StatusCode);
        var app=await Complete(client,graph);
        for(var n=1;n<10;n++) app=await Upload(client,app,category:"SupportingDocument");
        await Upload(client,app,category:"SupportingDocument",expected:HttpStatusCode.Conflict);
        await using(var db=Db()) {var doc=await db.ApplicationDocuments.FirstAsync(x=>x.ApplicationId==Id(app)); File.Delete(Path.Combine(fixture.Documents,doc.StorageKey.ToString("N")+".object"));}
        await Submit(client,app,expected:HttpStatusCode.BadRequest);
        await using(var db=Db()) {var campaign=await db.Campaigns.FindAsync(graph.Campaign); campaign!.Status=CampaignStatus.Archived; await db.SaveChangesAsync();}
        await Submit(client,app,expected:HttpStatusCode.Conflict);
        using var fresh=await Candidate(); Assert.Equal(HttpStatusCode.Conflict,(await fresh.PostAsJsonAsync("/api/applications",new {campaignId=graph.Campaign,stageId=graph.Stage})).StatusCode);
    }
    [SqlServerFact]
    public async Task ConcurrentSubmissionFreezesProfileAndRetainsHistoricalDocument()
    {
        using var client=await Candidate(); var graph=await Graph(); var app=await Complete(client,graph); var key=Guid.NewGuid();
        var responses=await Task.WhenAll(Enumerable.Range(0,2).Select(_=>client.PostAsJsonAsync(Root(Id(app))+"/submit",new {rowVersion=Version(app),requestId=key})));
        foreach(var response in responses) await Body(response);
        var profile=await Body(await client.GetAsync("/api/candidates/me"));
        await Body(await client.PutAsJsonAsync("/api/candidates/me",new {rowVersion=profile.GetProperty("rowVersion").GetString(),dateOfBirth="2012-06-15",city="Plovdiv",addressLine="New address"}));
        var frozen=await Get(client,Id(app)); Assert.Equal("Sofia",frozen.GetProperty("lastSubmission").GetProperty("payload").GetProperty("personalInformation").GetProperty("city").GetString());
        await using(var db=Db()) { Assert.Equal(1,await db.SubmissionSnapshots.CountAsync(x=>x.ApplicationId==Id(app))); var entity=await db.Applications.FindAsync(Id(app)); entity!.Status=ApplicationStatus.ReturnedForCorrection; entity.Revision++; await db.SaveChangesAsync(); }
        fixture.AdmissionClock.Now=Open.AddDays(1); app=await Get(client,Id(app)); var doc=app.GetProperty("documents")[0].GetProperty("id").GetGuid();
        using(var delete=new HttpRequestMessage(HttpMethod.Delete,Root(Id(app))+"/documents/"+doc) {Content=JsonContent.Create(new {rowVersion=Version(app)})}) await Body(await client.SendAsync(delete));
        Guid storageKey; await using(var db=Db()) { var metadata=await db.ApplicationDocuments.FindAsync(doc); Assert.False(metadata!.CanPurgeFile); storageKey=metadata.StorageKey; }
        var file=Path.Combine(fixture.Documents,storageKey.ToString("N")+".object"); File.SetLastWriteTimeUtc(file,Open.AddDays(-3).UtcDateTime);
        fixture.AdmissionClock.Now=Open.AddDays(4); using(var scope=fixture.Admission.Services.CreateScope()) await scope.ServiceProvider.GetRequiredService<DocumentStorageReconciler>().SweepAsync(CancellationToken.None);
        Assert.True(File.Exists(file));
    }
}
