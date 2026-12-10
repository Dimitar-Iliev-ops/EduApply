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

public abstract class CandidateWorkflowDriver
{
    protected readonly AuthenticationFixture fixture;
    protected static readonly DateTimeOffset Open = new(2027,1,1,0,0,0,TimeSpan.Zero);
    protected static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.7\nSynthetic protected integration fixture\n%%EOF\n");
    protected CandidateWorkflowDriver(AuthenticationFixture fixture) { this.fixture=fixture; fixture.AdmissionClock.Now=Open; }
    protected AdmissionDbContext Db() => new(new DbContextOptionsBuilder<AdmissionDbContext>().UseSqlServer(fixture.AdmissionConnection).Options);
    protected static string Tag() => Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
    protected static int Id(JsonElement app) => app.GetProperty("application").GetProperty("id").GetInt32();
    protected static string Version(JsonElement app) => app.GetProperty("application").GetProperty("rowVersion").GetString()!;
    protected static string Root(int id) => "/api/applications/"+id;
    protected static async Task<JsonElement> Body(HttpResponseMessage response,HttpStatusCode expected=HttpStatusCode.OK)
    {
        var text=await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode==expected,$"Expected {expected}; received {response.StatusCode}: {text}");
        using var json=JsonDocument.Parse(text); return json.RootElement.Clone();
    }
    protected async Task<HttpClient> Candidate()
    {
        using var browser=fixture.Browser(); await AuthenticationFixture.CsrfAsync(browser);
        var email=Tag()+"@example.test"; const string password="Synthetic-Candidate-Phase06-123!";
        await Body(await browser.PostAsJsonAsync("/api/auth/register",new { firstName="Candidate",lastName="Fixture",email,password,confirmPassword=password }),HttpStatusCode.Created);
        var token=await AuthenticationFixture.AccessAsync(browser,email,password);
        var client=fixture.Admission.CreateClient(new() { BaseAddress=new Uri("https://localhost") });
        client.DefaultRequestHeaders.Authorization=new("Bearer",token); return client;
    }
    // Test setup seeds valid configuration only; all candidate behavior uses real Identity + Admission HTTP and SQL.
    protected async Task<(int Campaign,int Stage,int Exam,int Grade,int[] Classes)> Graph()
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
    protected static async Task<JsonElement> Create(HttpClient client,int campaign,int stage) => await Body(await client.PostAsJsonAsync("/api/applications",new { campaignId=campaign,stageId=stage }),HttpStatusCode.Created);
    protected static async Task<JsonElement> Get(HttpClient client,int id) => await Body(await client.GetAsync(Root(id)));
    protected static async Task<JsonElement> Upload(HttpClient client,JsonElement app,string category="EducationCertificate",string name="certificate.pdf",string mime="application/pdf",byte[]? content=null,HttpStatusCode expected=HttpStatusCode.OK)
    {
        using var form=new MultipartFormDataContent(); form.Add(new StringContent(Version(app)),"rowVersion"); form.Add(new StringContent(category),"category");
        var file=new ByteArrayContent(content??Pdf); file.Headers.ContentType=new(mime); form.Add(file,"file",name);
        return await Body(await client.PostAsync(Root(Id(app))+"/documents",form),expected);
    }
    protected static async Task<JsonElement> Profile(HttpClient client)
    {
        var profile=await Body(await client.GetAsync("/api/candidates/me"));
        return await Body(await client.PutAsJsonAsync("/api/candidates/me",new { dateOfBirth="2012-06-15",city="Sofia",addressLine="Synthetic address",rowVersion=profile.GetProperty("rowVersion").GetString() }));
    }
    protected async Task<JsonElement> Complete(HttpClient client,(int Campaign,int Stage,int Exam,int Grade,int[] Classes) graph)
    {
        await Profile(client); var app=await Create(client,graph.Campaign,graph.Stage); var path=Root(Id(app));
        app=await Body(await client.PutAsJsonAsync(path,new { previousSchoolName="Previous fixture school",rowVersion=Version(app) }));
        app=await Body(await client.PutAsJsonAsync(path+"/exam-results",new { rowVersion=Version(app),results=new[] { new { subjectId=graph.Exam,score=85.1234m },new { subjectId=graph.Grade,score=5.75m } } }));
        app=await Body(await client.PutAsJsonAsync(path+"/preferences",new { rowVersion=Version(app),classIds=graph.Classes }));
        return await Upload(client,app);
    }
    protected static async Task<JsonElement> Submit(HttpClient client,JsonElement app,bool resubmit=false,Guid? key=null,HttpStatusCode expected=HttpStatusCode.OK) =>
        await Body(await client.PostAsJsonAsync(Root(Id(app))+(resubmit?"/resubmit":"/submit"),new { rowVersion=Version(app),requestId=key??Guid.NewGuid() }),expected);

}
