using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduApply.Admission.DAL;
using EduApply.Admission.DAL.Configuration;
using Microsoft.EntityFrameworkCore;
namespace EduApply.Integration.Tests;
public sealed class AdmissionAdministrationTests : IClassFixture<AuthenticationFixture>
{
    private readonly AuthenticationFixture fixture;
    private static readonly DateTimeOffset Open=new(2027,1,1,0,0,0,TimeSpan.Zero);
    private static string Code() => Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
    public AdmissionAdministrationTests(AuthenticationFixture fixture)
    { this.fixture=fixture; fixture.AdmissionClock.Now=new(2026,12,10,0,0,0,TimeSpan.Zero); }
    private async Task<HttpClient> AdminAsync()
    {
        using var identity=fixture.Browser(); var access=await AuthenticationFixture.AccessAsync(identity,"admin@example.test","Synthetic-Admin-Password123!");
        var client=fixture.Admission.CreateClient(new() { BaseAddress=new Uri("https://localhost") }); client.DefaultRequestHeaders.Authorization=new("Bearer",access); return client;
    }
    private static int Id(JsonElement value) => value.GetProperty("id").GetInt32();
    private static string Revision(JsonElement value) => value.GetProperty("rowVersion").GetString()!;
    private static async Task<JsonElement> BodyAsync(HttpResponseMessage response,HttpStatusCode expected)
    {
        Assert.Equal(expected,response.StatusCode);
        var text=await response.Content.ReadAsStringAsync();
        if (text.Length==0) return default;
        using var document=JsonDocument.Parse(text); return document.RootElement.Clone();
    }
    private static async Task<JsonElement> CreateAsync(HttpClient client,string resource,object body) =>
        await BodyAsync(await client.PostAsJsonAsync("/api/admin/"+resource,body),HttpStatusCode.Created);
    private static object StageRequest(int campaign,string name="Round 1",string? rowVersion=null) => new
    {
        campaignId=campaign,name,sequence=1,applicationsOpenUtc=Open,applicationsCloseUtc=Open.AddDays(1),reviewOpenUtc=Open.AddDays(1),
        correctionDeadlineUtc=Open.AddDays(2),reviewCloseUtc=Open.AddDays(3),rankingAvailableUtc=Open.AddDays(4),publicationNotBeforeUtc=Open.AddDays(5),
        rowVersion
    };
    private static object FormulaRequest(int subject,string name="Formula",string strategy="WeightedExams",decimal coefficient=1,string? rowVersion=null) => new
    { name,description="Structured test formula",strategyKey=strategy,maximumScore=strategy=="NormalizedWeightedExams"?100:100*coefficient,decimalPlaces=2,roundingMode="ToEven",isActive=true,
        components=new[] { new { subjectId=subject,coefficient,isRequired=true } },rowVersion };
    private static object ClassRequest(AdministrationGraph graph,int capacity=26,string? rowVersion=null,int? school=null,string? code=null,int? formula=null,bool active=true) => new
    {
        campaignId=Id(graph.Campaign),schoolId=school??Id(graph.School),programId=Id(graph.Program),code=code??graph.Class.GetProperty("code").GetString(),
        name="Class",description="Test class",capacity,isActive=active,scoreFormulaId=formula??Id(graph.Formula),eligibilitySubjectId=Id(graph.Subject),minimumEligibilityScore=50,rowVersion
    };
    private async Task<AdministrationGraph> GraphAsync(HttpClient client)
    {
        var code=Code();
        var campaign=await CreateAsync(client,"campaigns",new { name="Campaign "+code,academicYearStart=2027,admissionInformation="Public admission information" });
        var school=await CreateAsync(client,"schools",new { name="School "+code,code,city="Sofia",description="School information",isActive=true });
        var program=await CreateAsync(client,"programs",new { schoolId=Id(school),name="Program "+code,code,specialty="Programming",studyProfile="STEM",isActive=true });
        var subject=await CreateAsync(client,"subjects",new { name="Configured exam "+code,code,minimumScore=0,maximumScore=100,resultType="ExamScore",isActive=true });
        // Create requests intentionally omit rowVersion; unknown fields are rejected by the API.
        var formula=await CreateAsync(client,"formulas",new { name="Formula "+code,strategyKey="WeightedExams",maximumScore=100,decimalPlaces=2,roundingMode="ToEven",isActive=true,
            components=new[] { new { subjectId=Id(subject),coefficient=1,isRequired=true } } });
        var schoolClass=await CreateAsync(client,"classes",new { campaignId=Id(campaign),schoolId=Id(school),programId=Id(program),code,name="Class "+code,description="Configured class",capacity=26,isActive=true,
            scoreFormulaId=Id(formula),eligibilitySubjectId=Id(subject),minimumEligibilityScore=50 });
        var stage=await CreateAsync(client,"stages",new { campaignId=Id(campaign),name="Round 1",sequence=1,applicationsOpenUtc=Open,applicationsCloseUtc=Open.AddDays(1),reviewOpenUtc=Open.AddDays(1),
            correctionDeadlineUtc=Open.AddDays(2),reviewCloseUtc=Open.AddDays(3),rankingAvailableUtc=Open.AddDays(4),publicationNotBeforeUtc=Open.AddDays(5) });
        return new(campaign,school,program,subject,formula,schoolClass,stage);
    }
    private async Task ActivateAsync(HttpClient admin,AdministrationGraph graph)
    { await BodyAsync(await admin.PostAsJsonAsync("/api/admin/campaigns/"+Id(graph.Campaign)+"/activate",new { rowVersion=Revision(graph.Campaign) }),HttpStatusCode.OK); }
    private AdmissionDbContext Database() => new(new DbContextOptionsBuilder<AdmissionDbContext>().UseSqlServer(fixture.AdmissionConnection).Options);

    [SqlServerFact]
    public async Task AllConfigurationOperationsRequireAdministratorAtDirectService()
    {
        using var admin=await AdminAsync();
        using var anonymous=fixture.Admission.CreateClient(new() { BaseAddress=new Uri("https://localhost") });
        using var candidateIdentity=fixture.Browser(); await AuthenticationFixture.CsrfAsync(candidateIdentity);
        var email=Code()+"@example.test"; const string password="Synthetic-Candidate-Phase05-123!";
        Assert.Equal(HttpStatusCode.Created,(await candidateIdentity.PostAsJsonAsync("/api/auth/register",new { firstName="Test",lastName="Candidate",email,password,confirmPassword=password })).StatusCode);
        var candidateAccess=await AuthenticationFixture.AccessAsync(candidateIdentity,email,password);
        using var candidate=fixture.Admission.CreateClient(new() { BaseAddress=new Uri("https://localhost") }); candidate.DefaultRequestHeaders.Authorization=new("Bearer",candidateAccess);
        using var adminIdentity=fixture.Browser(); await AuthenticationFixture.AccessAsync(adminIdentity,"admin@example.test","Synthetic-Admin-Password123!");
        var commissionEmail=Code()+"@example.test";
        Assert.Equal(HttpStatusCode.Created,(await adminIdentity.PostAsJsonAsync("/api/admin/users/commission",new { firstName="Test",lastName="Commission",email=commissionEmail,password })).StatusCode);
        using var commissionIdentity=fixture.Browser(); var commissionAccess=await AuthenticationFixture.AccessAsync(commissionIdentity,commissionEmail,password);
        using var commission=fixture.Admission.CreateClient(new() { BaseAddress=new Uri("https://localhost") }); commission.DefaultRequestHeaders.Authorization=new("Bearer",commissionAccess);
        foreach (var resource in new[] { "campaigns","stages","schools","programs","classes","subjects","formulas" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync("/api/admin/"+resource)).StatusCode);
            foreach (var denied in new[] { candidate,commission })
            {
                Assert.Equal(HttpStatusCode.Forbidden,(await denied.GetAsync("/api/admin/"+resource)).StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden,(await denied.PostAsJsonAsync("/api/admin/"+resource,new { })).StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden,(await denied.PutAsJsonAsync("/api/admin/"+resource+"/1",new { })).StatusCode);
            }
            Assert.Equal(HttpStatusCode.OK,(await admin.GetAsync("/api/admin/"+resource)).StatusCode);
        }
        foreach (var route in new[] { "dashboard", "applications", "applications/1", "audit" })
        {
            var path = "/api/admin/reports/" + route;
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await candidate.GetAsync(path)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await commission.GetAsync(path)).StatusCode);
        }
        var roles = await BodyAsync(await adminIdentity.GetAsync("/api/admin/users?role=CommissionMember&search=" + commissionEmail), HttpStatusCode.OK);
        Assert.Equal(commissionEmail, Assert.Single(roles.GetProperty("items").EnumerateArray()).GetProperty("email").GetString());
        using var scope=fixture.Admission.Services.CreateScope();
        // The real RequestActor also guards direct BLL invocation outside an authenticated request.
        await Assert.ThrowsAsync<EduApply.ServiceDefaults.Security.ApiFailureException>(()=>scope.ServiceProvider.GetRequiredService<EduApply.Admission.BLL.Administration.ISchoolAdministrationService>()
            .ListAsync(new(),CancellationToken.None));
    }
    [SqlServerFact]
    public async Task AdministratorReportsExposeOwnedCountsAndOnlySafeAuditMetadata()
    {
        using var admin = await AdminAsync();
        var graph = await GraphAsync(admin);
        await ActivateAsync(admin, graph);
        var campaign = Id(graph.Campaign);
        var dashboard = await BodyAsync(await admin.GetAsync("/api/admin/reports/dashboard"), HttpStatusCode.OK);
        Assert.True(dashboard.GetProperty("activeCampaigns").GetInt64() >= 1);
        Assert.True(dashboard.GetProperty("availablePlaces").GetInt64() >= 26);
        var counts = dashboard.GetProperty("campaigns").EnumerateArray().Single(item => item.GetProperty("id").GetInt32() == campaign);
        Assert.Equal(1, counts.GetProperty("stageCount").GetInt32());
        var audit = await BodyAsync(await admin.GetAsync("/api/admin/reports/audit?operation=Activate"), HttpStatusCode.OK);
        var entry = audit.GetProperty("items").EnumerateArray().First();
        Assert.Equal("Activate", entry.GetProperty("operation").GetString());
        Assert.False(entry.TryGetProperty("changeInformation", out _));
        Assert.False(entry.TryGetProperty("correlationId", out _));
        var activity = await BodyAsync(await admin.GetAsync("/api/admin/reports/audit?administrativeOnly=true&pageSize=3"), HttpStatusCode.OK);
        Assert.All(activity.GetProperty("items").EnumerateArray(), item =>
            Assert.Contains(item.GetProperty("operation").GetString(), new[] { "Create", "Update", "Activate", "Archive", "CreateVersion", "SetStatus" }));
        var empty = await BodyAsync(await admin.GetAsync("/api/admin/reports/applications?applicationIds=2147483647"), HttpStatusCode.OK);
        Assert.Equal(0, empty.GetProperty("totalCount").GetInt64());
    }

    [SqlServerFact]
    public async Task EveryConfigurationTypePersistsAndSupportsSafeEdits()
    {
        using var admin=await AdminAsync(); var g=await GraphAsync(admin);
        var campaignUpdate=new { name="Edited "+Code(),academicYearStart=2028,admissionInformation="Updated public details",rowVersion=Revision(g.Campaign) };
        var changed=await BodyAsync(await admin.PutAsJsonAsync("/api/admin/campaigns/"+Id(g.Campaign),campaignUpdate),HttpStatusCode.OK);
        Assert.Equal(2028,changed.GetProperty("academicYearStart").GetInt32());
        Assert.NotEqual(Revision(g.Campaign),Revision(changed));
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync("/api/admin/campaigns/"+Id(g.Campaign),campaignUpdate)).StatusCode);
        await BodyAsync(await admin.PutAsJsonAsync("/api/admin/stages/"+Id(g.Stage),StageRequest(Id(g.Campaign),"Edited round",Revision(g.Stage))),HttpStatusCode.OK);
        await BodyAsync(await admin.PutAsJsonAsync("/api/admin/schools/"+Id(g.School),new { code=g.School.GetProperty("code").GetString(),name="Edited school",city="Plovdiv",isActive=true,rowVersion=Revision(g.School) }),HttpStatusCode.OK);
        await BodyAsync(await admin.PutAsJsonAsync("/api/admin/programs/"+Id(g.Program),new { schoolId=Id(g.School),code=g.Program.GetProperty("code").GetString(),name="Edited program",specialty="Networks",studyProfile="Technology",isActive=true,rowVersion=Revision(g.Program) }),HttpStatusCode.OK);
        var revisedClass=await BodyAsync(await admin.PutAsJsonAsync("/api/admin/classes/"+Id(g.Class),ClassRequest(g,30,Revision(g.Class))),HttpStatusCode.OK);
        await BodyAsync(await admin.PutAsJsonAsync("/api/admin/subjects/"+Id(g.Subject),new { code=g.Subject.GetProperty("code").GetString(),name="Edited input",minimumScore=0,maximumScore=100,resultType="ExamScore",isActive=true,rowVersion=Revision(g.Subject) }),HttpStatusCode.OK);
        var version=await BodyAsync(await admin.PutAsJsonAsync("/api/admin/formulas/"+Id(g.Formula),FormulaRequest(Id(g.Subject),"Version 2",rowVersion:Revision(g.Formula))),HttpStatusCode.OK);
        Assert.Equal(2,version.GetProperty("version").GetInt32());
        await BodyAsync(await admin.PutAsJsonAsync("/api/admin/classes/"+Id(g.Class),ClassRequest(g,30,Revision(revisedClass),formula:Id(version))),HttpStatusCode.OK);
        await using var db=Database();
        Assert.Equal(30,(await db.Classes.SingleAsync(x=>x.Id==Id(g.Class))).Capacity);
        Assert.Equal(Id(version),(await db.Classes.SingleAsync(x=>x.Id==Id(g.Class))).ScoreFormulaId);
        Assert.Equal(1,(await db.Formulas.SingleAsync(x=>x.Id==Id(g.Formula))).Version);
        foreach (var (resource,id) in new[] { ("campaigns",Id(g.Campaign)),("stages",Id(g.Stage)),("schools",Id(g.School)),("programs",Id(g.Program)),("classes",Id(g.Class)),("subjects",Id(g.Subject)),("formulas",Id(version)) })
            Assert.Equal(HttpStatusCode.OK,(await admin.GetAsync("/api/admin/"+resource+"/"+id)).StatusCode);
    }
    [SqlServerFact]
    public async Task InvalidRelationshipsCapacitiesAndDuplicateCodesAreRejected()
    {
        using var admin=await AdminAsync(); var g=await GraphAsync(admin);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PutAsJsonAsync("/api/admin/classes/"+Id(g.Class),ClassRequest(g,0,Revision(g.Class)))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PutAsJsonAsync("/api/admin/classes/"+Id(g.Class),ClassRequest(g,1001,Revision(g.Class)))).StatusCode);
        var otherSchool=await CreateAsync(admin,"schools",new { code=Code(),name="Other school",city="Sofia" });
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PutAsJsonAsync("/api/admin/classes/"+Id(g.Class),ClassRequest(g,rowVersion:Revision(g.Class),school:Id(otherSchool)))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await admin.PostAsJsonAsync("/api/admin/programs",new { schoolId=int.MaxValue,code=Code(),name="Missing school" })).StatusCode);
        var request=new { campaignId=Id(g.Campaign),schoolId=Id(g.School),programId=Id(g.Program),code=g.Class.GetProperty("code").GetString()!.ToLowerInvariant(),name="Duplicate",capacity=10,scoreFormulaId=Id(g.Formula) };
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync("/api/admin/classes",request)).StatusCode);
        await using var db=Database(); Assert.Equal(1,await db.Classes.CountAsync(x=>x.CampaignId==Id(g.Campaign)));
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PutAsJsonAsync("/api/admin/classes/"+Id(g.Class),new { rowVersion=Revision(g.Class),campaignId=Id(g.Campaign),schoolId=Id(g.School),programId=Id(g.Program),code=Code(),name="Bad threshold",capacity=26,scoreFormulaId=Id(g.Formula),eligibilitySubjectId=Id(g.Subject),minimumEligibilityScore=101 })).StatusCode);
    }
    [SqlServerFact]
    public async Task InvalidDatesUnqualifiedTimesAndOverlappingStagesAreRejected()
    {
        using var admin=await AdminAsync(); var g=await GraphAsync(admin);
        var bad=new { campaignId=Id(g.Campaign),name="Invalid",sequence=2,applicationsOpenUtc=Open.AddDays(10),applicationsCloseUtc=Open.AddDays(9),reviewOpenUtc=Open.AddDays(11),correctionDeadlineUtc=Open.AddDays(12),reviewCloseUtc=Open.AddDays(13),rankingAvailableUtc=Open.AddDays(14),publicationNotBeforeUtc=Open.AddDays(15) };
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync("/api/admin/stages",bad)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync("/api/admin/stages",new { campaignId=Id(g.Campaign),name="Overlap",sequence=2,applicationsOpenUtc=Open.AddDays(4),applicationsCloseUtc=Open.AddDays(5),reviewOpenUtc=Open.AddDays(5),correctionDeadlineUtc=Open.AddDays(6),reviewCloseUtc=Open.AddDays(7),rankingAvailableUtc=Open.AddDays(8),publicationNotBeforeUtc=Open.AddDays(9) })).StatusCode);
        var payload=JsonSerializer.SerializeToNode(bad)!; payload["applicationsOpenUtc"]="2027-02-01T10:00:00";
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync("/api/admin/stages",payload)).StatusCode);
        payload["applicationsOpenUtc"]=42;
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync("/api/admin/stages",payload)).StatusCode);
        payload["applicationsOpenUtc"]="2027-02-01T10:00:00+02:00";
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync("/api/admin/stages",payload)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync("/api/admin/campaigns/"+Id(g.Campaign)+"/activate",new { rowVersion="AAAAAAAAAAA=" })).StatusCode);
    }
    [SqlServerFact]
    public async Task ActivationFreezesConfigurationAndDeadlineBoundariesUseTheServerClock()
    {
        using var admin=await AdminAsync(); var g=await GraphAsync(admin); await ActivateAsync(admin,g);
        fixture.AdmissionClock.Now=Open;
        var stage=await BodyAsync(await admin.GetAsync("/api/admin/stages/"+Id(g.Stage)),HttpStatusCode.OK); Assert.True(stage.GetProperty("window").GetProperty("canSubmit").GetBoolean());
        fixture.AdmissionClock.Now=Open.AddDays(1);
        stage=await BodyAsync(await admin.GetAsync("/api/admin/stages/"+Id(g.Stage)),HttpStatusCode.OK);
        Assert.False(stage.GetProperty("window").GetProperty("canSubmit").GetBoolean()); Assert.True(stage.GetProperty("window").GetProperty("canCorrect").GetBoolean());
        fixture.AdmissionClock.Now=Open.AddDays(2);
        stage=await BodyAsync(await admin.GetAsync("/api/admin/stages/"+Id(g.Stage)),HttpStatusCode.OK); Assert.False(stage.GetProperty("window").GetProperty("canCorrect").GetBoolean()); Assert.True(stage.GetProperty("window").GetProperty("canReview").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync("/api/admin/classes/"+Id(g.Class),ClassRequest(g,25,Revision(g.Class)))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync("/api/admin/stages/"+Id(g.Stage),StageRequest(Id(g.Campaign),"Late edit",Revision(g.Stage)))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync("/api/admin/schools/"+Id(g.School),new { code=g.School.GetProperty("code").GetString(),name="Late school edit",city="Sofia",isActive=true,rowVersion=Revision(g.School) })).StatusCode);
    }
    [SqlServerFact]
    public async Task FormulaVersionsRemainPinnedAndConcurrentVersionCreationHasOneWinner()
    {
        using var admin=await AdminAsync(); var g=await GraphAsync(admin);
        var update=FormulaRequest(Id(g.Subject),"New version",strategy:"NormalizedWeightedExams",coefficient:0.5m,rowVersion:Revision(g.Formula));
        var responses=await Task.WhenAll(admin.PutAsJsonAsync("/api/admin/formulas/"+Id(g.Formula),update),admin.PutAsJsonAsync("/api/admin/formulas/"+Id(g.Formula),update));
        Assert.Equal(1,responses.Count(x=>x.StatusCode==HttpStatusCode.OK)); Assert.Equal(1,responses.Count(x=>x.StatusCode==HttpStatusCode.Conflict));
        var previous=await BodyAsync(await admin.GetAsync("/api/admin/formulas/"+Id(g.Formula)),HttpStatusCode.OK);
        Assert.Equal(1,previous.GetProperty("components")[0].GetProperty("coefficient").GetDecimal());
        var pinned=await BodyAsync(await admin.GetAsync("/api/admin/classes/"+Id(g.Class)),HttpStatusCode.OK); Assert.Equal(Id(g.Formula),pinned.GetProperty("scoreFormulaId").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync("/api/admin/formulas/"+Id(g.Formula)+"/status",new { isActive=false,rowVersion=Revision(g.Formula) })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync("/api/admin/subjects/"+Id(g.Subject),new { code=g.Subject.GetProperty("code").GetString(),name="Range changed",minimumScore=0,maximumScore=200,resultType="ExamScore",isActive=true,rowVersion=Revision(g.Subject) })).StatusCode);
    }
    [SqlServerFact]
    public async Task InvalidFormulaAndSubjectConfigurationsNeverCreateAuditOrDataRows()
    {
        using var admin=await AdminAsync(); var g=await GraphAsync(admin); await using var db=Database(); var before=await db.AuditLogs.CountAsync();
        foreach (var formula in new object[] {
            new { name="Unknown",strategyKey="execute(code)",maximumScore=100,components=new[]{new{subjectId=Id(g.Subject),coefficient=1}} },
            new { name="Negative",strategyKey="WeightedExams",maximumScore=100,components=new[]{new{subjectId=Id(g.Subject),coefficient=-1}} },
            new { name="Precision",strategyKey="WeightedExams",maximumScore=100,components=new[]{new{subjectId=Id(g.Subject),coefficient=0.12345m}} },
            new { name="Empty",strategyKey="WeightedExams",maximumScore=100,components=Array.Empty<object>() },
            new { name="Null",strategyKey="WeightedExams",maximumScore=100,components=new object?[]{null} },
            new { name="Optional",strategyKey="WeightedExams",maximumScore=100,components=new[]{new{subjectId=Id(g.Subject),coefficient=1,isRequired=false}} },
            new { name="Duplicate",strategyKey="WeightedExams",maximumScore=100,components=new[]{new{subjectId=Id(g.Subject),coefficient=1},new{subjectId=Id(g.Subject),coefficient=2}} }
        }) Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync("/api/admin/formulas",formula)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync("/api/admin/subjects",new { code=Code(),name="Bad range",minimumScore=100,maximumScore=1,resultType="ExamScore" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync("/api/admin/subjects",new { code=Code(),name="Bad type",minimumScore=0,maximumScore=100,resultType="Script" })).StatusCode);
        Assert.Equal(before,await db.AuditLogs.CountAsync());
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync("/api/admin/subjects/"+Id(g.Subject),new { code=g.Subject.GetProperty("code").GetString(),name="Inactive input",minimumScore=0,maximumScore=100,resultType="ExamScore",isActive=false,rowVersion=Revision(g.Subject) })).StatusCode);
    }
    [SqlServerFact]
    public async Task PublicCatalogOnlyShowsActivatedReferencedDataAndNeverPrivateProfiles()
    {
        using var admin=await AdminAsync(); var g=await GraphAsync(admin);
        using var visitor=fixture.Admission.CreateClient(new(){BaseAddress=new Uri("https://localhost")});
        var draft=await BodyAsync(await visitor.GetAsync("/api/v1/admission/campaigns/"+Id(g.Campaign)),HttpStatusCode.NotFound);
        Assert.Equal(404,draft.GetProperty("status").GetInt32());
        var unused=await CreateAsync(admin,"schools",new { code=Code(),name="Unpublished school",city="Sofia" });
        var secretFormula=await CreateAsync(admin,"formulas",new { name="Unassigned formula",strategyKey="WeightedExams",maximumScore=100,components=new[]{new{subjectId=Id(g.Subject),coefficient=1}} });
        await ActivateAsync(admin,g);
        foreach (var (resource,id) in new[]{("campaigns",Id(g.Campaign)),("schools",Id(g.School)),("programs",Id(g.Program)),("classes",Id(g.Class)),("formulas",Id(g.Formula)),("subjects",Id(g.Subject))})
        {
            var response=await visitor.GetAsync("/api/v1/admission/"+resource+"/"+id); Assert.Equal(HttpStatusCode.OK,response.StatusCode);
            var json=await response.Content.ReadAsStringAsync(); Assert.DoesNotContain("rowVersion",json); Assert.DoesNotContain("identitySubjectId",json); Assert.DoesNotContain("actorId",json);
        }
        Assert.Equal(HttpStatusCode.NotFound,(await visitor.GetAsync("/api/v1/admission/schools/"+Id(unused))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await visitor.GetAsync("/api/v1/admission/formulas/"+Id(secretFormula))).StatusCode);
        var classes=await BodyAsync(await visitor.GetAsync("/api/v1/admission/classes?campaignId="+Id(g.Campaign)),HttpStatusCode.OK);
        Assert.Equal(1,classes.GetProperty("totalCount").GetInt64()); Assert.Equal(26,classes.GetProperty("items")[0].GetProperty("capacity").GetInt32());
        Assert.Equal(HttpStatusCode.MethodNotAllowed,(await visitor.PostAsJsonAsync("/api/v1/admission/classes",new{})).StatusCode);
    }
    [SqlServerFact]
    public async Task PaginationSortingFiltersAndAuditCorrelationAreRealSqlBehavior()
    {
        using var admin=await AdminAsync(); var g=await GraphAsync(admin);
        foreach(var resource in new[]{"campaigns","stages","schools","programs","classes","subjects","formulas"})
        {
            var page=await BodyAsync(await admin.GetAsync("/api/admin/"+resource+"?page=2147483647&pageSize=100&sortBy=id&descending=true"),HttpStatusCode.OK);
            Assert.Equal(0,page.GetProperty("items").GetArrayLength());
            Assert.Equal(HttpStatusCode.BadRequest,(await admin.GetAsync("/api/admin/"+resource+"?sortBy=Name%3BDROP")).StatusCode);
        }
        var filter=await BodyAsync(await admin.GetAsync("/api/admin/classes?campaignId="+Id(g.Campaign)+"&schoolId="+Id(g.School)+"&active=true&search="+g.Class.GetProperty("code").GetString()),HttpStatusCode.OK);
        Assert.Equal(1,filter.GetProperty("totalCount").GetInt64());
        admin.DefaultRequestHeaders.Add("X-Correlation-ID","phase05-audit-check");
        var updated=await BodyAsync(await admin.PutAsJsonAsync("/api/admin/classes/"+Id(g.Class),ClassRequest(g,29,Revision(g.Class))),HttpStatusCode.OK);
        await using var db=Database(); var audit=await db.AuditLogs.SingleAsync(x=>x.CorrelationId=="phase05-audit-check");
        Assert.Equal("SchoolClass",audit.ResourceType); Assert.Equal(Id(g.Class).ToString(),audit.ResourceId); Assert.Equal("Update",audit.Operation);
        Assert.NotEmpty(audit.ActorId); Assert.Contains("Capacity",audit.ChangeInformation); Assert.DoesNotContain("password",audit.ChangeInformation,StringComparison.OrdinalIgnoreCase);
        Assert.Equal(TimeSpan.Zero,audit.CreatedUtc.Offset);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync("/api/admin/classes/"+Id(g.Class),ClassRequest(g,31,Revision(g.Class)))).StatusCode);
        Assert.Equal(1,await db.AuditLogs.CountAsync(x=>x.CorrelationId=="phase05-audit-check"));
        Assert.Equal(29,updated.GetProperty("capacity").GetInt32());
    }
    [SqlServerFact]
    public async Task ArchiveKeepsHistoryAndCannotBeUsedBeforeActivePeriodsEnd()
    {
        using var admin=await AdminAsync(); var g=await GraphAsync(admin); await ActivateAsync(admin,g);
        var current=await BodyAsync(await admin.GetAsync("/api/admin/campaigns/"+Id(g.Campaign)),HttpStatusCode.OK);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync("/api/admin/campaigns/"+Id(g.Campaign)+"/archive",new { rowVersion=Revision(current) })).StatusCode);
        fixture.AdmissionClock.Now=Open.AddDays(5);
        var archived=await BodyAsync(await admin.PostAsJsonAsync("/api/admin/campaigns/"+Id(g.Campaign)+"/archive",new { rowVersion=Revision(current) }),HttpStatusCode.OK);
        Assert.Equal("Archived",archived.GetProperty("status").GetString());
        using var visitor=fixture.Admission.CreateClient(new(){BaseAddress=new Uri("https://localhost")});
        Assert.Equal(HttpStatusCode.NotFound,(await visitor.GetAsync("/api/v1/admission/campaigns/"+Id(g.Campaign))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await admin.GetAsync("/api/admin/classes/"+Id(g.Class))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync("/api/admin/classes/"+Id(g.Class),ClassRequest(g,1,Revision(g.Class)))).StatusCode);
        await using var db=Database(); Assert.True(await db.Formulas.AnyAsync(x=>x.Id==Id(g.Formula))); Assert.True(await db.Classes.AnyAsync(x=>x.Id==Id(g.Class)));
    }
    [SqlServerFact]
    public async Task CampaignActivationRequiresCompleteFutureConfiguration()
    {
        using var admin=await AdminAsync();
        var empty=await CreateAsync(admin,"campaigns",new { name="Empty "+Code(),academicYearStart=2027 });
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync("/api/admin/campaigns/"+Id(empty)+"/activate",new { rowVersion=Revision(empty) })).StatusCode);
        var g=await GraphAsync(admin); fixture.AdmissionClock.Now=Open.AddTicks(1);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync("/api/admin/campaigns/"+Id(g.Campaign)+"/activate",new { rowVersion=Revision(g.Campaign) })).StatusCode);
        fixture.AdmissionClock.Now=Open;
        await ActivateAsync(admin,g); // Inclusive opening boundary allows activation and immediate submission eligibility.
    }
    [SqlServerFact]
    public async Task ClassScopeAndRelationalConstraintsAreEnforcedBySqlServer()
    {
        using var admin=await AdminAsync(); var g=await GraphAsync(admin);
        var otherCampaign=await CreateAsync(admin,"campaigns",new { name="Other "+Code(),academicYearStart=2027 });
        await CreateAsync(admin,"classes",new { campaignId=Id(otherCampaign),schoolId=Id(g.School),programId=Id(g.Program),code=g.Class.GetProperty("code").GetString(),name="Same code in another campaign",capacity=10,scoreFormulaId=Id(g.Formula) });
        var otherSchool=await CreateAsync(admin,"schools",new { code=Code(),name="Foreign school",city="Sofia" });
        await using var db=Database();
        db.Classes.Add(new SchoolClass { CampaignId=Id(g.Campaign),SchoolId=Id(otherSchool),ProgramId=Id(g.Program),Code=Code(),Name="Invalid database relationship",Capacity=20,ScoreFormulaId=Id(g.Formula) });
        await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());
    }

}
