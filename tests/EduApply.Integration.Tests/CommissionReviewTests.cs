using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduApply.Admission.BLL.Reviews;
using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Integration.Tests;

public sealed class CommissionReviewTests(AuthenticationFixture fixture) : CandidateWorkflowDriver(fixture), IClassFixture<AuthenticationFixture>
{
    private static string Staff(int id)=>"/api/commission/applications/"+id;
    private async Task<HttpClient> Member()
    {
        using var identity=fixture.Browser();await AuthenticationFixture.AccessAsync(identity,"admin@example.test","Synthetic-Admin-Password123!");
        var email=Tag()+"@example.test";const string password="Synthetic-Commission-Phase07-123!";
        await Body(await identity.PostAsJsonAsync("/api/admin/users/commission",new {firstName="Review",lastName="Fixture",email,password}),HttpStatusCode.Created);
        using var login=fixture.Browser();var token=await AuthenticationFixture.AccessAsync(login,email,password);
        var client=fixture.Admission.CreateClient(new() {BaseAddress=new Uri("https://localhost")});client.DefaultRequestHeaders.Authorization=new("Bearer",token);return client;
    }
    private static object Decision(JsonElement detail,string? comment=null)=>new {rowVersion=Version(detail),reviewRowVersion=detail.GetProperty("reviews").EnumerateArray().Last().GetProperty("rowVersion").GetString(),comment};
    private static Task<JsonElement> Start(HttpClient member,JsonElement app)=>BodyResponse(member,app);
    private static async Task<JsonElement> BodyResponse(HttpClient member,JsonElement app)=>await Body(await member.PostAsJsonAsync(Staff(Id(app))+"/start-review",new {rowVersion=Version(app)}));
    private async Task<(JsonElement App,int Campaign,int Stage)> Submitted(HttpClient candidate)
    {var g=await Graph();var app=await Complete(candidate,g);return(await Submit(candidate,app),g.Campaign,g.Stage);}

    [SqlServerFact]
    public async Task RealReturnCorrectionResubmissionAndApprovalPreserveBothReviews()
    {
        using var candidate=await Candidate();using var member=await Member();var (app,campaign,stage)=await Submitted(candidate);var id=Id(app);
        var queue = await Body(await member.GetAsync($"/api/commission/applications?campaignId={campaign}&stageId={stage}"));
        var row = Assert.Single(queue.GetProperty("items").EnumerateArray());
        Assert.Equal(1, row.GetProperty("documentCount").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(row.GetProperty("campaignName").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(row.GetProperty("stageName").GetString()));
        var scopes = await Body(await member.GetAsync("/api/commission/scope-options"));
        Assert.Contains(scopes.EnumerateArray(), item => item.GetProperty("campaignId").GetInt32() == campaign && item.GetProperty("stageId").GetInt32() == stage);
        Assert.Equal(HttpStatusCode.Forbidden, (await candidate.GetAsync("/api/commission/scope-options")).StatusCode);
        fixture.AdmissionClock.Now=Open.AddDays(1);var started=await Start(member,app);
        Assert.Equal("UnderReview",started.GetProperty("application").GetProperty("status").GetString());Assert.True(started.GetProperty("canReturn").GetBoolean());
        var file=started.GetProperty("submission").GetProperty("payload").GetProperty("documents")[0].GetProperty("id").GetString();
        using(var response=await member.GetAsync(Staff(id)+"/documents/"+file+"?preview=true")) {Assert.Equal(HttpStatusCode.OK,response.StatusCode);Assert.Equal(Pdf,await response.Content.ReadAsByteArrayAsync());Assert.True(response.Headers.CacheControl!.NoStore);}
        var returned=await Body(await member.PostAsJsonAsync(Staff(id)+"/return",Decision(started,"Please correct the previous school name.")));
        var history=await Body(await candidate.GetAsync(Root(id)+"/history"));Assert.Contains(history.EnumerateArray(),x=>x.GetProperty("reason").GetString()=="Please correct the previous school name.");
        var ownReviews=await Body(await candidate.GetAsync(Root(id)+"/reviews"));Assert.Single(ownReviews.EnumerateArray());Assert.Equal("ReturnedForCorrection",ownReviews[0].GetProperty("decision").GetString());
        var changed=await Body(await candidate.PutAsJsonAsync(Root(id),new {rowVersion=Version(returned),previousSchoolName="Corrected private school"}));
        var pending=await Body(await member.GetAsync(Staff(id)));Assert.Equal("Previous fixture school",pending.GetProperty("submission").GetProperty("payload").GetProperty("previousSchoolName").GetString());
        Assert.Equal(HttpStatusCode.BadRequest,(await candidate.PutAsJsonAsync(Root(id),new {rowVersion=Version(changed),previousSchoolName="Tamper",comment="Remove review"})).StatusCode);
        var resubmitted=await Submit(candidate,changed,resubmit:true);var next=await Start(member,resubmitted);
        var approved=await Body(await member.PostAsJsonAsync(Staff(id)+"/approve",Decision(next,"Evidence checked.")));
        Assert.Equal("Approved",approved.GetProperty("application").GetProperty("status").GetString());Assert.Equal(2,approved.GetProperty("reviews").GetArrayLength());
        Assert.Equal("Corrected private school",approved.GetProperty("submission").GetProperty("payload").GetProperty("previousSchoolName").GetString());
        Assert.Equal(app.GetProperty("application").GetProperty("registrationNumber").GetInt64(),approved.GetProperty("application").GetProperty("registrationNumber").GetInt64());
        Assert.Equal(HttpStatusCode.Conflict,(await member.PostAsJsonAsync(Staff(id)+"/approve",Decision(next))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await candidate.PutAsJsonAsync(Root(id),new {rowVersion=Version(approved),previousSchoolName="After approval"})).StatusCode);
        await using var db=Db();Assert.Equal(2,await db.ApplicationReviews.CountAsync(x=>x.ApplicationId==id));Assert.Equal(2,await db.SubmissionSnapshots.CountAsync(x=>x.ApplicationId==id));
        Assert.Equal(7,await db.ApplicationStatusHistory.CountAsync(x=>x.ApplicationId==id));
        fixture.AdmissionClock.Now=Open.AddDays(4);
        using var scope=fixture.Ranking.Services.CreateScope();var eligibility=await scope.ServiceProvider.GetRequiredService<EduApply.Ranking.BLL.Communication.IAdmissionEligibilityClient>().GetAsync(campaign,stage);
        Assert.False(eligibility.IsSnapshot);Assert.Equal(id,Assert.Single(eligibility.Items).ApplicationId);Assert.Equal(2,eligibility.Items[0].SubmissionRevision);Assert.Equal(2,eligibility.Items[0].ExamResults.Count);
    }
    [SqlServerFact]
    public async Task CandidateAdministratorAnonymousAndDirectBllCannotUseCommissionPermissions()
    {
        using var candidate=await Candidate();using var member=await Member();var (app,_,_)=await Submitted(candidate);fixture.AdmissionClock.Now=Open.AddDays(1);var detail=await Start(member,app);var id=Id(app);
        using var anonymous=fixture.Admission.CreateClient(new() {BaseAddress=new Uri("https://localhost")});using var admin=fixture.Admission.CreateClient(new() {BaseAddress=new Uri("https://localhost")});
        using(var identity=fixture.Browser()) {admin.DefaultRequestHeaders.Authorization=new("Bearer",await AuthenticationFixture.AccessAsync(identity,"admin@example.test","Synthetic-Admin-Password123!"));}
        var doc=detail.GetProperty("submission").GetProperty("payload").GetProperty("documents")[0].GetProperty("id").GetString();
        foreach(var (client,status) in new[] {(anonymous,HttpStatusCode.Unauthorized),(candidate,HttpStatusCode.Forbidden),(admin,HttpStatusCode.Forbidden)})
        {
            foreach(var path in new[]{"/api/commission/dashboard","/api/commission/applications",Staff(id),Staff(id)+"/reviews",Staff(id)+"/documents/"+doc}) Assert.Equal(status,(await client.GetAsync(path)).StatusCode);
            foreach(var suffix in new[]{"/start-review","/approve","/return"}) Assert.Equal(status,(await client.PostAsJsonAsync(Staff(id)+suffix,Decision(detail,"Valid meaningful reason"))).StatusCode);
        }
        using var scope=fixture.Admission.Services.CreateScope();await Assert.ThrowsAsync<EduApply.ServiceDefaults.Security.ApiFailureException>(()=>scope.ServiceProvider.GetRequiredService<ICommissionReviews>().DashboardAsync(new(),CancellationToken.None));
    }
    [SqlServerFact]
    public async Task QueueUsesFrozenNamesAllDocumentedScopeAndSafeFiltersAndSorts()
    {
        using var candidate=await Candidate();using var other=await Candidate();using var member=await Member();var (app,campaign,stage)=await Submitted(candidate);var second=await Submitted(other);
        var draftGraph=await Graph();var draft=await Create(candidate,draftGraph.Campaign,draftGraph.Stage);
        Assert.Equal(HttpStatusCode.NotFound,(await member.GetAsync(Staff(Id(draft)))).StatusCode);
        var all=await Body(await member.GetAsync("/api/commission/applications?sortBy=registrationNumber&descending=false&pageSize=100"));Assert.Contains(all.GetProperty("items").EnumerateArray(),x=>x.GetProperty("id").GetInt32()==Id(second.App));
        var number=app.GetProperty("application").GetProperty("registrationNumber").GetInt64();
        var root="/api/commission/applications?campaignId="+campaign+"&stageId="+stage;
        foreach(var filter in new[]{"&candidateName=Candidate","&status=Submitted","&registrationNumber="+number,"&search="+number,"&submittedFromUtc=2027-01-01T00:00:00Z&submittedToUtc=2027-01-02T00:00:00Z","&sortBy=candidateName","&sortBy=status"})
        {var result=await Body(await member.GetAsync(root+filter));Assert.Equal(1,result.GetProperty("totalCount").GetInt64());Assert.Equal(Id(app),result.GetProperty("items")[0].GetProperty("id").GetInt32());}
        foreach(var filter in new[]{"&status=Draft","&sortBy=secretSql","&submittedFromUtc=2027-01-01T00:00:00%2B02:00","&page=0","&pageSize=101"}) Assert.Equal(HttpStatusCode.BadRequest,(await member.GetAsync(root+filter)).StatusCode);
        var beyond=await Body(await member.GetAsync(root+"&page=2147483647&pageSize=100"));Assert.Empty(beyond.GetProperty("items").EnumerateArray());
        fixture.AdmissionClock.Now=Open.AddDays(1);var started=await Start(member,app);var reviewer=started.GetProperty("reviews")[0].GetProperty("reviewerId").GetString();
        var assigned=await Body(await member.GetAsync(root+"&reviewerId="+reviewer));Assert.Equal(1,assigned.GetProperty("totalCount").GetInt64());
        Assert.DoesNotContain("securityStamp",started.GetRawText(),StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("refreshToken",started.GetRawText(),StringComparison.OrdinalIgnoreCase);
    }
    [SqlServerFact]
    public async Task TwoReviewersCannotStealOrOverwriteAClaimedReview()
    {
        using var candidate=await Candidate();using var first=await Member();using var second=await Member();var (app,_,_)=await Submitted(candidate);fixture.AdmissionClock.Now=Open.AddDays(1);
        var attempts=await Task.WhenAll(new[]{first,second}.Select(m=>m.PostAsJsonAsync(Staff(Id(app))+"/start-review",new {rowVersion=Version(app)})));
        var winner=Array.FindIndex(attempts,x=>x.StatusCode==HttpStatusCode.OK);Assert.InRange(winner,0,1);Assert.Single(attempts,x=>x.StatusCode==HttpStatusCode.Conflict);
        var detail=await Body(attempts[winner]);var clients=new[]{first,second};var owner=clients[winner];var nonowner=clients[1-winner];
        Assert.Equal(HttpStatusCode.Conflict,(await nonowner.PostAsJsonAsync(Staff(Id(app))+"/approve",Decision(detail))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await nonowner.PostAsJsonAsync(Staff(Id(app))+"/return",Decision(detail,"Please correct school information"))).StatusCode);
        var decisions=await Task.WhenAll(Enumerable.Range(0,2).Select(_=>owner.PostAsJsonAsync(Staff(Id(app))+"/approve",Decision(detail))));
        Assert.Single(decisions,x=>x.StatusCode==HttpStatusCode.OK);Assert.Single(decisions,x=>x.StatusCode==HttpStatusCode.Conflict);
        await using var db=Db();Assert.Equal(1,await db.ApplicationReviews.CountAsync(x=>x.ApplicationId==Id(app)));Assert.Equal(1,await db.ApplicationStatusHistory.CountAsync(x=>x.ApplicationId==Id(app)&&x.ToStatus==ApplicationStatus.Approved));
    }
    [SqlServerFact]
    public async Task MeaningfulCommentsAndExactReviewCorrectionDeadlinesAreRequired()
    {
        using var candidate=await Candidate();using var member=await Member();var (app,_,_)=await Submitted(candidate);
        Assert.Equal(HttpStatusCode.Conflict,(await member.PostAsJsonAsync(Staff(Id(app))+"/start-review",new {rowVersion=Version(app)})).StatusCode);
        fixture.AdmissionClock.Now=Open.AddDays(1);var started=await Start(member,app);
        foreach(var comment in new[]{"","          ","Short","..........","\u200B\u200B\u200B\u200B\u200B\u200B\u200B\u200B\u200B\u200B"}) Assert.Equal(HttpStatusCode.BadRequest,(await member.PostAsJsonAsync(Staff(Id(app))+"/return",Decision(started,comment))).StatusCode);
        var wrongReview=new {rowVersion=Version(started),reviewRowVersion=Convert.ToBase64String(new byte[8]),comment="Please correct school information"};Assert.Equal(HttpStatusCode.Conflict,(await member.PostAsJsonAsync(Staff(Id(app))+"/return",wrongReview)).StatusCode);
        fixture.AdmissionClock.Now=Open.AddDays(2);Assert.Equal(HttpStatusCode.Conflict,(await member.PostAsJsonAsync(Staff(Id(app))+"/return",Decision(started,"Return after correction deadline"))).StatusCode);
        fixture.AdmissionClock.Now=Open.AddDays(3);Assert.Equal(HttpStatusCode.Conflict,(await member.PostAsJsonAsync(Staff(Id(app))+"/approve",Decision(started))).StatusCode);
        await using var db=Db();Assert.Equal(ApplicationStatus.UnderReview,(await db.Applications.FindAsync(Id(app)))!.Status);Assert.Null((await db.ApplicationReviews.SingleAsync(x=>x.ApplicationId==Id(app))).Decision);
    }
    [SqlServerFact]
    public async Task ReviewerReadsHistoricalDocumentsAndNeverUnsubmittedReplacementBytes()
    {
        using var candidate=await Candidate();using var member=await Member();var (app,_,_)=await Submitted(candidate);fixture.AdmissionClock.Now=Open.AddDays(1);var detail=await Start(member,app);
        var original=detail.GetProperty("submission").GetProperty("payload").GetProperty("documents")[0].GetProperty("id").GetString();
        var returned=await Body(await member.PostAsJsonAsync(Staff(Id(app))+"/return",Decision(detail,"Please replace the education certificate.")));
        using(var request=new HttpRequestMessage(HttpMethod.Delete,Root(Id(app))+"/documents/"+original) {Content=JsonContent.Create(new {rowVersion=Version(returned)})}) app=await Body(await candidate.SendAsync(request));
        app=await Upload(candidate,app);var replacement=app.GetProperty("documents")[0].GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.NotFound,(await member.GetAsync(Staff(Id(app))+"/documents/"+replacement)).StatusCode);
        using(var old=await member.GetAsync(Staff(Id(app))+"/documents/"+original)) {Assert.Equal(HttpStatusCode.OK,old.StatusCode);Assert.Equal(Pdf,await old.Content.ReadAsByteArrayAsync());}
        app=await Submit(candidate,app,resubmit:true);
        Assert.Equal(HttpStatusCode.OK,(await member.GetAsync(Staff(Id(app))+"/documents/"+replacement)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await member.GetAsync(Staff(Id(app))+"/documents/"+original)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await member.GetAsync(Staff(Id(app))+"/documents/"+original+"?submissionRevision=1")).StatusCode);
        using var intruder=await Candidate();Assert.Equal(HttpStatusCode.NotFound,(await intruder.GetAsync(Root(Id(app))+"/reviews")).StatusCode);
    }
    [SqlServerFact]
    public async Task DashboardCountsArePersistedScopedAndExcludeDrafts()
    {
        using var candidate=await Candidate();using var member=await Member();var (app,campaign,stage)=await Submitted(candidate);
        var path="/api/commission/dashboard?campaignId="+campaign+"&stageId="+stage;
        var pending=await Body(await member.GetAsync(path));Assert.Equal(1,pending.GetProperty("totalSubmittedApplications").GetInt64());Assert.Equal(1,pending.GetProperty("pendingReviews").GetInt64());Assert.Empty(pending.GetProperty("recentReviewActivity").EnumerateArray());
        fixture.AdmissionClock.Now=Open.AddDays(1);var started=await Start(member,app);
        var active=await Body(await member.GetAsync(path));Assert.Equal(1,active.GetProperty("underReviewApplications").GetInt64());Assert.Equal(0,active.GetProperty("pendingReviews").GetInt64());Assert.Single(active.GetProperty("recentReviewActivity").EnumerateArray());
        await Body(await member.PostAsJsonAsync(Staff(Id(app))+"/return",Decision(started,"Please correct previous school details.")));
        var returned=await Body(await member.GetAsync(path));Assert.Equal(1,returned.GetProperty("returnedApplications").GetInt64());Assert.Equal("ReturnedForCorrection",returned.GetProperty("recentReviewActivity")[0].GetProperty("decision").GetString());
        var empty=await Body(await member.GetAsync("/api/commission/dashboard?campaignId=2147483647"));Assert.Equal(0,empty.GetProperty("totalSubmittedApplications").GetInt64());
    }
    [SqlServerFact]
    public async Task ApprovalRejectsCorruptEvidenceAndScopeHidesUnactivatedCampaigns()
    {
        using var candidate=await Candidate();using var member=await Member();var (app,campaign,_)=await Submitted(candidate);fixture.AdmissionClock.Now=Open.AddDays(1);
        var started=await Start(member,app);string file;
        await using(var db=Db()) {var doc=await db.ApplicationDocuments.FirstAsync(x=>x.ApplicationId==Id(app));file=Path.Combine(fixture.Documents,doc.StorageKey.ToString("N")+".object");}
        await File.WriteAllTextAsync(file,"corrupt evidence");
        Assert.Equal(HttpStatusCode.ServiceUnavailable,(await member.PostAsJsonAsync(Staff(Id(app))+"/approve",Decision(started))).StatusCode);
        await using(var db=Db()) {Assert.Equal(ApplicationStatus.UnderReview,(await db.Applications.FindAsync(Id(app)))!.Status);Assert.Null((await db.ApplicationReviews.SingleAsync(x=>x.ApplicationId==Id(app))).Decision);}
        await File.WriteAllBytesAsync(file,Pdf);await Body(await member.PostAsJsonAsync(Staff(Id(app))+"/approve",Decision(started)));
        await using(var db=Db()) {var value=await db.Campaigns.FindAsync(campaign);value!.Status=CampaignStatus.Draft;await db.SaveChangesAsync();}
        Assert.Equal(HttpStatusCode.NotFound,(await member.GetAsync(Staff(Id(app)))).StatusCode);
        var queue=await Body(await member.GetAsync("/api/commission/applications?campaignId="+campaign));Assert.Equal(0,queue.GetProperty("totalCount").GetInt64());
    }
    [SqlServerFact]
    public async Task EligibilityExcludesEveryUnapprovedStateAndAStatusWithoutApprovalEvidence()
    {
        using var member=await Member();var graph=await Graph();var apps=new List<JsonElement>();
        for(var n=0;n<6;n++)
        {
            using var candidate=await Candidate();var app=await Complete(candidate,graph);
            apps.Add(n==0?app:await Submit(candidate,app));
        }
        fixture.AdmissionClock.Now=Open.AddDays(1);
        await Start(member,apps[2]);
        var returned=await Start(member,apps[3]);await Body(await member.PostAsJsonAsync(Staff(Id(apps[3]))+"/return",Decision(returned,"Please correct the school information.")));
        var approved=await Start(member,apps[4]);await Body(await member.PostAsJsonAsync(Staff(Id(apps[4]))+"/approve",Decision(approved)));
        // Deliberately inconsistent storage fixture: a status flag alone must never establish eligibility.
        await using(var db=Db()) {var corrupt=await db.Applications.FindAsync(Id(apps[5]));corrupt!.Status=ApplicationStatus.Approved;corrupt.Revision++;await db.SaveChangesAsync();}
        fixture.AdmissionClock.Now=Open.AddDays(4);using var scope=fixture.Ranking.Services.CreateScope();
        var result=await scope.ServiceProvider.GetRequiredService<EduApply.Ranking.BLL.Communication.IAdmissionEligibilityClient>().GetAsync(graph.Campaign,graph.Stage);
        Assert.Equal(1,result.TotalCount);Assert.Equal(Id(apps[4]),Assert.Single(result.Items).ApplicationId);
    }
    [SqlServerFact]
    public async Task EligibilityIsInternalScopedApprovedOnlyAndFailsClosedOnCorruption()
    {
        using var candidate=await Candidate();using var member=await Member();var (app,campaign,stage)=await Submitted(candidate);
        using var internalClient=fixture.Admission.CreateClient(new() {BaseAddress=new Uri("https://localhost")});var path="/internal/v1/ranking-eligibility?campaignId="+campaign+"&stageId="+stage;
        Assert.Equal(HttpStatusCode.Unauthorized,(await internalClient.GetAsync(path)).StatusCode);
        internalClient.DefaultRequestHeaders.Authorization=new("Bearer",fixture.InternalToken);Assert.Equal(HttpStatusCode.Forbidden,(await internalClient.GetAsync(path)).StatusCode);
        internalClient.DefaultRequestHeaders.Authorization=new("Bearer",fixture.EligibilityToken);Assert.Equal(HttpStatusCode.Conflict,(await internalClient.GetAsync(path)).StatusCode);
        fixture.AdmissionClock.Now=Open.AddDays(1);var started=await Start(member,app);await Body(await member.PostAsJsonAsync(Staff(Id(app))+"/approve",Decision(started)));
        var otherGraph=await Graph();fixture.AdmissionClock.Now=Open;using var second=await Candidate();var other=await Complete(second,otherGraph);await Submit(second,other);
        fixture.AdmissionClock.Now=Open.AddDays(4);var eligible=await Body(await internalClient.GetAsync(path));Assert.Equal(1,eligible.GetProperty("totalCount").GetInt64());Assert.Single(eligible.GetProperty("items").EnumerateArray());Assert.False(eligible.GetProperty("isSnapshot").GetBoolean());
        Assert.DoesNotContain("personalInformation",eligible.GetRawText());Assert.DoesNotContain("email",eligible.GetRawText());
        await using(var db=Db()) {var doc=await db.ApplicationDocuments.FirstAsync(x=>x.ApplicationId==Id(app));await File.WriteAllTextAsync(Path.Combine(fixture.Documents,doc.StorageKey.ToString("N")+".object"),"corrupt");}
        Assert.Equal(HttpStatusCode.ServiceUnavailable,(await internalClient.GetAsync(path)).StatusCode);
        await using(var db=Db()) {var value=await db.Campaigns.FindAsync(campaign);value!.Status=CampaignStatus.Archived;await db.SaveChangesAsync();}
        Assert.Equal(HttpStatusCode.Conflict,(await internalClient.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await member.GetAsync(Staff(Id(app)))).StatusCode);
    }
}
