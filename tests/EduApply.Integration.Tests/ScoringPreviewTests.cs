using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduApply.Admission.BLL.Scoring;
using EduApply.Ranking.BLL.Scoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Integration.Tests;
public sealed class ScoringPreviewTests(AuthenticationFixture fixture) : CandidateWorkflowDriver(fixture),IClassFixture<AuthenticationFixture>
{
    private async Task<HttpClient> Admin()
    {
        using var identity=fixture.Browser();var token=await AuthenticationFixture.AccessAsync(identity,"admin@example.test","Synthetic-Admin-Password123!");
        var client=fixture.Admission.CreateClient(new() {BaseAddress=new Uri("https://localhost")});client.DefaultRequestHeaders.Authorization=new("Bearer",token);return client;
    }
    private async Task<HttpClient> Member()
    {
        using var identity=fixture.Browser();await AuthenticationFixture.AccessAsync(identity,"admin@example.test","Synthetic-Admin-Password123!");
        var email=Tag()+"@example.test";const string password="Synthetic-Scoring-Review123!";
        await Body(await identity.PostAsJsonAsync("/api/admin/users/commission",new {firstName="Score",lastName="Review",email,password}),HttpStatusCode.Created);
        using var browser=fixture.Browser();var token=await AuthenticationFixture.AccessAsync(browser,email,password);
        var client=fixture.Admission.CreateClient(new() {BaseAddress=new Uri("https://localhost")});client.DefaultRequestHeaders.Authorization=new("Bearer",token);return client;
    }
    private static object Mixed(int exam,int grade,string name="Mixed example")=>new {name,strategyKey="ExamAndGrade",maximumScore=240,components=new[]{new {subjectId=exam,coefficient=2,isRequired=true},new {subjectId=grade,coefficient=40,isRequired=true}}};
    private static decimal Total(JsonElement preview,int index=0)=>preview.GetProperty("classes")[index].GetProperty("calculation").GetProperty("totalScore").GetDecimal();
    private static object Decision(JsonElement detail,string comment)=>new {rowVersion=Version(detail),reviewRowVersion=detail.GetProperty("reviews").EnumerateArray().Last().GetProperty("rowVersion").GetString(),comment};
    [SqlServerFact]
    public async Task UnsavedAdminExamplesCalculateWithoutWritingAndValidateMaxima()
    {
        using var admin=await Admin();var g=await Graph();await using var db=Db();var before=await db.Formulas.CountAsync();
        var result=await Body(await admin.PostAsJsonAsync("/api/admin/formulas/preview",new {formula=Mixed(g.Exam,g.Grade),version=7,results=new[]{new {subjectId=g.Exam,score=85.1234m},new {subjectId=g.Grade,score=5.75m}}}));
        Assert.True(result.GetProperty("isValid").GetBoolean());Assert.Equal(207.75m,result.GetProperty("totalScore").GetDecimal());Assert.Equal(7,result.GetProperty("formulaVersion").GetInt32());Assert.Equal(JsonValueKind.Null,result.GetProperty("formulaId").ValueKind);Assert.Equal(2,result.GetProperty("components").GetArrayLength());Assert.Equal(before,await db.Formulas.CountAsync());
        var bad=new {name="Inconsistent maximum",strategyKey="WeightedExams",maximumScore=200,components=new[]{new{subjectId=g.Exam,coefficient=1}}};
        var preview=await Body(await admin.PostAsJsonAsync("/api/admin/formulas/preview",new {formula=bad,results=new[]{new {subjectId=g.Exam,score=50}}}));Assert.False(preview.GetProperty("isValid").GetBoolean());Assert.Equal(JsonValueKind.Null,preview.GetProperty("totalScore").ValueKind);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync("/api/admin/formulas",bad)).StatusCode);
        var strategies=await Body(await admin.GetAsync("/api/admin/formulas/strategies"));Assert.Equal(4,strategies.GetArrayLength());
    }
    [SqlServerFact]
    public async Task EachSelectedClassUsesItsPinnedVersionAndRealDistinctStrategy()
    {
        using var candidate=await Candidate();using var admin=await Admin();var g=await Graph();
        var formula=await Body(await admin.PostAsJsonAsync("/api/admin/formulas",Mixed(g.Exam,g.Grade)),HttpStatusCode.Created);
        await using(var db=Db()) {var c=await db.Classes.FindAsync(g.Classes[1]);c!.ScoreFormulaId=formula.GetProperty("id").GetInt32();await db.SaveChangesAsync();}
        var app=await Complete(candidate,g);var preview=await Body(await candidate.GetAsync(Root(Id(app))+"/score-preview"));Assert.Equal(90.87m,Total(preview));Assert.Equal(207.75m,Total(preview,1));
        var version=await Body(await admin.PutAsJsonAsync("/api/admin/formulas/"+formula.GetProperty("id").GetInt32(),new {name="Mixed version two",strategyKey="ExamAndGrade",maximumScore=140,components=new[]{new{subjectId=g.Exam,coefficient=1},new{subjectId=g.Grade,coefficient=40}},rowVersion=formula.GetProperty("rowVersion").GetString()}));
        Assert.Equal(2,version.GetProperty("version").GetInt32());Assert.Equal(formula.GetProperty("definitionId").GetString(),version.GetProperty("definitionId").GetString());
        var unchanged=await Body(await candidate.GetAsync(Root(Id(app))+"/score-preview?classId="+g.Classes[1]));Assert.Equal(207.75m,Total(unchanged));Assert.Equal(1,unchanged.GetProperty("classes")[0].GetProperty("calculation").GetProperty("formulaVersion").GetInt32());
        await using var verify=Db();Assert.Equal(2,await verify.Formulas.CountAsync(x=>x.DefinitionId==Guid.Parse(formula.GetProperty("definitionId").GetString()!)));
    }
    [SqlServerFact]
    public async Task PreviewRolesOwnershipInternalScopeAndOpenApiAreEnforced()
    {
        using var candidate=await Candidate();using var other=await Candidate();using var admin=await Admin();using var member=await Member();var g=await Graph();var app=await Complete(candidate,g);var path=Root(Id(app))+"/score-preview";
        Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync(path)).StatusCode);Assert.Equal(HttpStatusCode.Forbidden,(await admin.GetAsync(path)).StatusCode);Assert.Equal(HttpStatusCode.Forbidden,(await member.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await candidate.PostAsJsonAsync("/api/admin/formulas/preview",new {})).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await candidate.GetAsync(path+"?classId=2147483647")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await member.GetAsync("/api/commission/applications/"+Id(app)+"/score-preview")).StatusCode);
        using var internalClient=fixture.Ranking.CreateClient(new() {BaseAddress=new Uri("https://localhost")});
        Assert.Equal(HttpStatusCode.Unauthorized,(await internalClient.GetAsync("/internal/v1/score-strategies")).StatusCode);
        internalClient.DefaultRequestHeaders.Authorization=new("Bearer",fixture.EligibilityToken);Assert.Equal(HttpStatusCode.Unauthorized,(await internalClient.GetAsync("/internal/v1/score-strategies")).StatusCode);
        internalClient.DefaultRequestHeaders.Authorization=new("Bearer",fixture.ScoringToken);Assert.Equal(HttpStatusCode.OK,(await internalClient.GetAsync("/internal/v1/score-strategies")).StatusCode);
        var schema=await Body(await admin.GetAsync("/openapi/v1.json"));Assert.True(schema.GetProperty("paths").TryGetProperty("/api/admin/formulas/preview",out _));Assert.True(schema.GetProperty("paths").TryGetProperty("/api/commission/applications/{id}/score-preview",out _));
        Assert.Equal(HttpStatusCode.BadRequest,(await candidate.PutAsJsonAsync(Root(Id(app))+"/exam-results",new {rowVersion=Version(app),results=new[]{new {subjectId=g.Exam}}})).StatusCode);
    }
    [SqlServerFact]
    public async Task CommissionPreviewsSavedRevisionsWhileCandidatePreviewsPermittedCorrections()
    {
        using var candidate=await Candidate();using var member=await Member();var g=await Graph();var app=await Complete(candidate,g);app=await Submit(candidate,app);var staff="/api/commission/applications/"+Id(app);
        var original=await Body(await member.GetAsync(staff+"/score-preview"));Assert.Equal(90.87m,Total(original));
        fixture.AdmissionClock.Now=Open.AddDays(1);var started=await Body(await member.PostAsJsonAsync(staff+"/start-review",new{rowVersion=Version(app)}));
        var returned=await Body(await member.PostAsJsonAsync(staff+"/return",Decision(started,"Please correct the declared examination score.")));
        app=await Body(await candidate.PutAsJsonAsync(Root(Id(app))+"/exam-results",new {rowVersion=Version(returned),results=new[]{new{subjectId=g.Exam,score=90.1234m},new{subjectId=g.Grade,score=5.75m}}}));
        var current=await Body(await candidate.GetAsync(Root(Id(app))+"/score-preview"));Assert.Equal(95.87m,Total(current));Assert.Equal("CurrentCorrection",current.GetProperty("inputSource").GetString());Assert.Equal(90.87m,Total(await Body(await member.GetAsync(staff+"/score-preview"))));
        app=await Submit(candidate,app,resubmit:true);Assert.Equal(95.87m,Total(await Body(await member.GetAsync(staff+"/score-preview"))));Assert.Equal(90.87m,Total(await Body(await member.GetAsync(staff+"/score-preview?submissionRevision=1"))));
    }
    [SqlServerFact]
    public async Task MissingAndOptionalScoresProduceExplicitInformationWithoutZeroFilling()
    {
        using var admin=await Admin();var g=await Graph();
        var optional=new {name="Explicit optional",strategyKey="WeightedExams",maximumScore=106,components=new[]{new{subjectId=g.Exam,coefficient=1,isRequired=true},new{subjectId=g.Grade,coefficient=1,isRequired=false}}};
        Assert.Equal(HttpStatusCode.Created,(await admin.PostAsJsonAsync("/api/admin/formulas",optional)).StatusCode);
        var missing=await Body(await admin.PostAsJsonAsync("/api/admin/formulas/preview",new {formula=Mixed(g.Exam,g.Grade),results=new[]{new{subjectId=g.Exam,score=80}}}));Assert.False(missing.GetProperty("isValid").GetBoolean());Assert.Equal(JsonValueKind.Null,missing.GetProperty("totalScore").ValueKind);
        var omitted=await Body(await admin.PostAsJsonAsync("/api/admin/formulas/preview",new {formula=optional,results=new[]{new{subjectId=g.Exam,score=80}}}));Assert.True(omitted.GetProperty("isValid").GetBoolean());Assert.Equal(80m,omitted.GetProperty("totalScore").GetDecimal());Assert.Equal("OmittedOptional",omitted.GetProperty("components")[1].GetProperty("state").GetString());
    }
    [SqlServerFact]
    public async Task SameCalculatorServesHttpPreviewAndDirectRankingCalculationWithoutRankingStorage()
    {
        using var candidate=await Candidate();var g=await Graph();var app=await Complete(candidate,g);var viaHttp=await Body(await candidate.GetAsync(Root(Id(app))+"/score-preview?classId="+g.Classes[0]));
        using var scope=fixture.Ranking.Services.CreateScope();var engine=scope.ServiceProvider.GetRequiredService<IScoreCalculationService>();
        var formula=new EduApply.Ranking.BLL.Scoring.ScoreFormulaDefinition {Name="Direct verification",StrategyKey="WeightedExams",MaximumScore=106,Components=[new(g.Exam,"EXAM","Exam","ExamScore",0,100,1,1),new(g.Grade,"GRADE","Grade","Grade",2,6,2,1)]};
        var direct=engine.Calculate(new(formula,new() {Results=[new(g.Exam,85.1234m),new(g.Grade,5.75m)]}));Assert.Equal(direct.TotalScore,Total(viaHttp));Assert.Equal(direct.PolicyVersion,viaHttp.GetProperty("classes")[0].GetProperty("calculation").GetProperty("policyVersion").GetString());
        using var ranking=fixture.Ranking.CreateClient();Assert.Equal(HttpStatusCode.ServiceUnavailable,(await ranking.GetAsync("/health/ready")).StatusCode);
    }
    [SqlServerFact]
    public async Task SpecializedDefinitionPersistsItsScaledEntranceAndThreshold()
    {
        using var admin=await Admin();using var candidate=await Candidate();var g=await Graph();
        var entrance=await Body(await admin.PostAsJsonAsync("/api/admin/subjects",new {code="ENT"+Tag(),name="Entrance examination",minimumScore=0,maximumScore=20,resultType="ExamScore"}),HttpStatusCode.Created);var subject=entrance.GetProperty("id").GetInt32();
        var formula=await Body(await admin.PostAsJsonAsync("/api/admin/formulas",new {name="Specialized actual definition",strategyKey="SpecializedProgram",maximumScore=300,entranceSubjectId=subject,minimumEntranceScore=12,
            components=new[]{new {subjectId=subject,coefficient=2},new{subjectId=g.Exam,coefficient=1}}}),HttpStatusCode.Created);
        Assert.Equal(subject,formula.GetProperty("entranceSubjectId").GetInt32());Assert.Equal(12m,formula.GetProperty("minimumEntranceScore").GetDecimal());Assert.Equal("1",formula.GetProperty("strategyVersion").GetString());Assert.Equal("FinalOnly-v1",formula.GetProperty("policyVersion").GetString());
        await using(var db=Db()) {var c=await db.Classes.FindAsync(g.Classes[1]);c!.ScoreFormulaId=formula.GetProperty("id").GetInt32();await db.SaveChangesAsync();}
        var app=await Complete(candidate,g);app=await Body(await candidate.PutAsJsonAsync(Root(Id(app))+"/exam-results",new {rowVersion=Version(app),results=new[]{new{subjectId=g.Exam,score=85.1234m},new{subjectId=g.Grade,score=5.75m},new{subjectId=subject,score=16m}}}));
        var preview=await Body(await candidate.GetAsync(Root(Id(app))+"/score-preview?classId="+g.Classes[1]));Assert.Equal(245.12m,Total(preview));Assert.True(preview.GetProperty("classes")[0].GetProperty("calculation").GetProperty("isEligible").GetBoolean());
    }
    [SqlServerFact]
    public async Task OptionalInputsRemainOmittedThroughSubmissionAndCommissionPreview()
    {
        using var admin=await Admin();using var candidate=await Candidate();using var member=await Member();var g=await Graph();
        var formula=await Body(await admin.PostAsJsonAsync("/api/admin/formulas",new {name="Optional grade",strategyKey="WeightedExams",maximumScore=106,components=new[]{new{subjectId=g.Exam,coefficient=1,isRequired=true},new{subjectId=g.Grade,coefficient=1,isRequired=false}}}),HttpStatusCode.Created);
        await using(var db=Db()) {foreach(var id in g.Classes) {(await db.Classes.FindAsync(id))!.ScoreFormulaId=formula.GetProperty("id").GetInt32();}await db.SaveChangesAsync();}
        var app=await Complete(candidate,g);app=await Body(await candidate.PutAsJsonAsync(Root(Id(app))+"/exam-results",new {rowVersion=Version(app),results=new[]{new{subjectId=g.Exam,score=85.1234m}}}));
        app=await Submit(candidate,app);var preview=await Body(await member.GetAsync("/api/commission/applications/"+Id(app)+"/score-preview"));Assert.Equal(85.12m,Total(preview));Assert.Equal("OmittedOptional",preview.GetProperty("classes")[0].GetProperty("calculation").GetProperty("components")[1].GetProperty("state").GetString());
    }
    [SqlServerFact]
    public async Task InvalidLegacyMaximumIsReportedWithoutRewritingThePinnedVersion()
    {
        using var candidate=await Candidate();var g=await Graph();var app=await Complete(candidate,g);int formula;
        await using(var db=Db()) {formula=(await db.Classes.FindAsync(g.Classes[0]))!.ScoreFormulaId;var legacy=await db.Formulas.FindAsync(formula);legacy!.MaximumScore=200;await db.SaveChangesAsync();}
        var preview=await Body(await candidate.GetAsync(Root(Id(app))+"/score-preview?classId="+g.Classes[0]));var calculation=preview.GetProperty("classes")[0].GetProperty("calculation");Assert.False(calculation.GetProperty("isValid").GetBoolean());Assert.Equal(JsonValueKind.Null,calculation.GetProperty("totalScore").ValueKind);Assert.Contains(calculation.GetProperty("issues").EnumerateArray(),x=>x.GetProperty("code").GetString()=="maximum_score_mismatch");
        await using var verify=Db();var unchanged=await verify.Formulas.FindAsync(formula);Assert.Equal(1,unchanged!.Version);Assert.Equal(200m,unchanged.MaximumScore);
    }
    [SqlServerFact]
    public async Task RankingOutageDoesNotSaveUncheckedFormulasOrProduceFallbackScores()
    {
        using var admin=await Admin();using var candidate=await Candidate();var g=await Graph();var app=await Complete(candidate,g);await using var db=Db();var count=await db.Formulas.CountAsync();
        fixture.ScoringUnavailable=true;
        try
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await admin.PostAsJsonAsync("/api/admin/formulas",Mixed(g.Exam,g.Grade))).StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable,(await candidate.GetAsync(Root(Id(app))+"/score-preview")).StatusCode);
            Assert.Equal(count,await db.Formulas.CountAsync());
        }
        finally {fixture.ScoringUnavailable=false;}
    }
}
