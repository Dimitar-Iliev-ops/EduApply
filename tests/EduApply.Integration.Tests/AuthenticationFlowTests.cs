using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using EduApply.Identity.DAL;
using EduApply.Identity.BLL.Initialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
namespace EduApply.Integration.Tests;

public sealed class AuthenticationFlowTests(AuthenticationFixture fixture) : IClassFixture<AuthenticationFixture>
{
    private const string Password = "Synthetic-Candidate-Password123!";
    private static string Email() => Guid.NewGuid().ToString("N") + "@example.test";
    private static object Registration(string email, string password = Password) => new { firstName = "Test", lastName = "Candidate", email, password, confirmPassword = password };
    private static async Task<string> RegisteredIdAsync(HttpClient client, string email)
    {
        await AuthenticationFixture.CsrfAsync(client);
        var response = await client.PostAsJsonAsync("/api/auth/register", Registration(email));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("userId").GetString()!;
    }
    [SqlServerFact]
    public async Task RegistrationValidatesAndCreatesExactlyOneCandidateAndAdmissionProfile()
    {
        using var browser = fixture.Browser(); var email = Email();
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync("/api/auth/register", Registration(email))).StatusCode);
        await AuthenticationFixture.CsrfAsync(browser);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync("/api/auth/register", Registration(email, "weak"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync("/api/auth/register", new { firstName = "Test", lastName = "Candidate", email,
            password = Password, confirmPassword = Password, role = "Administrator" })).StatusCode);
        var id = await RegisteredIdAsync(browser, email);
        Assert.Equal(HttpStatusCode.Conflict, (await browser.PostAsJsonAsync("/api/auth/register", Registration(email.ToUpperInvariant()))).StatusCode);
        await using var db = IdentityDb();
        var account = await db.Users.SingleAsync(u => u.Id == id);
        Assert.True(account.RegistrationCompleted); Assert.NotEqual(Password, account.PasswordHash);
        var roles = await (from membership in db.UserRoles join role in db.Roles on membership.RoleId equals role.Id where membership.UserId == id select role.Name).ToListAsync();
        Assert.Equal(new[] { "Candidate" }, roles);
        using var admission = fixture.Admission.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var path = "/internal/v1/candidate-profiles/" + id;
        Assert.Equal(HttpStatusCode.Unauthorized, (await admission.PutAsJsonAsync(path, new { fullName = "Test Candidate" })).StatusCode);
        admission.DefaultRequestHeaders.Authorization = new("Bearer", fixture.LookupToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await admission.PutAsJsonAsync(path, new { fullName = "Test Candidate" })).StatusCode);
        admission.DefaultRequestHeaders.Authorization = new("Bearer", fixture.InternalToken);
        var repeated = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => admission.PutAsJsonAsync(path, new { fullName = "Test Candidate" })));
        Assert.All(repeated, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(HttpStatusCode.Conflict, (await admission.PutAsJsonAsync(path, new { fullName = "Different Candidate" })).StatusCode);
        await using var profiles = new EduApply.Admission.DAL.AdmissionDbContext(new DbContextOptionsBuilder<EduApply.Admission.DAL.AdmissionDbContext>().UseSqlServer(fixture.AdmissionConnection).Options);
        Assert.Equal(1, await profiles.CandidateProfiles.CountAsync(p => p.IdentitySubjectId == id));
    }
    [SqlServerFact]
    public async Task PartialRegistrationIsDurableAndRecoveryIsIdempotent()
    {
        using var browser = fixture.Browser(); var email = Email();
        await AuthenticationFixture.CsrfAsync(browser);
        fixture.AdmissionUnavailable = true;
        try
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await browser.PostAsJsonAsync("/api/auth/register", Registration(email))).StatusCode);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await browser.PostAsJsonAsync("/api/auth/login", new { email, password = Password })).StatusCode);
            await using var db = IdentityDb(); Assert.False((await db.Users.SingleAsync(x => x.Email == email)).RegistrationCompleted);
        }
        finally { fixture.AdmissionUnavailable = false; }
        var id = await RegisteredIdAsync(browser, email);
        await AuthenticationFixture.AccessAsync(browser, email, Password);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/auth/me")).StatusCode);
        using var scope = fixture.Identity.Services.CreateScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<EduApply.Identity.BLL.Authentication.IProfileProvisioner>().ProvisionAsync(id, CancellationToken.None));
    }
    [SqlServerFact]
    public async Task LoginRefreshReuseAndLogoutRevokeAccessImmediately()
    {
        using var browser = fixture.Browser(); var email = Email(); await RegisteredIdAsync(browser, email);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.PostAsJsonAsync("/api/auth/login", new { email, password = "wrong" })).StatusCode);
        browser.DefaultRequestHeaders.Authorization = null;
        var login = await browser.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = login.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith("__Host-EduApply.Refresh="));
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase); Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase); Assert.Contains("path=/", cookie, StringComparison.OrdinalIgnoreCase);
        var rawRefresh = cookie.Split(';')[0].Split('=', 2)[1];
        using var body = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        Assert.False(body.RootElement.TryGetProperty("refreshToken", out _));
        var access = body.RootElement.GetProperty("accessToken").GetString()!;
        browser.DefaultRequestHeaders.Authorization = new("Bearer", access);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/auth/me")).StatusCode);
        browser.DefaultRequestHeaders.Authorization = null;
        var rotated = await browser.PostAsync("/api/auth/refresh", null); Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        await using (var db = IdentityDb()) Assert.False(await db.RefreshTokens.AnyAsync(x => x.TokenHash == rawRefresh));
        // Replay the old cookie without copying a cookie jar; retain this browser's CSRF cookie/header.
        using var replay = fixture.Identity.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        var csrfResponse = await replay.GetAsync("/api/auth/csrf");
        using var csrfBody = JsonDocument.Parse(await csrfResponse.Content.ReadAsStringAsync());
        replay.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrfBody.RootElement.GetProperty("requestToken").GetString());
        replay.DefaultRequestHeaders.Add("Cookie", csrfResponse.Headers.GetValues("Set-Cookie").Single().Split(';')[0] + "; __Host-EduApply.Refresh=" + rawRefresh);
        Assert.Equal(HttpStatusCode.Unauthorized, (await replay.PostAsync("/api/auth/refresh", null)).StatusCode);
        browser.DefaultRequestHeaders.Authorization = new("Bearer", access);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me")).StatusCode);
        await AuthenticationFixture.AccessAsync(browser, email, Password);
        browser.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.PostAsync("/api/auth/refresh", null)).StatusCode);
    }
    [SqlServerFact]
    public async Task ConcurrentRefreshAllowsOneRotationThenRevokesTheReusedFamily()
    {
        using var browser = fixture.Browser(); var email = Email(); await RegisteredIdAsync(browser, email);
        var login = await browser.PostAsJsonAsync("/api/auth/login", new { email, password = Password }); login.EnsureSuccessStatusCode();
        var refresh = login.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith("__Host-EduApply.Refresh=")).Split(';')[0];
        using var parallel = fixture.Identity.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        var csrf = await parallel.GetAsync("/api/auth/csrf"); using var json = JsonDocument.Parse(await csrf.Content.ReadAsStringAsync());
        parallel.DefaultRequestHeaders.Add("Cookie", csrf.Headers.GetValues("Set-Cookie").Single().Split(';')[0] + "; " + refresh);
        parallel.DefaultRequestHeaders.Add("X-CSRF-TOKEN", json.RootElement.GetProperty("requestToken").GetString());
        var results = await Task.WhenAll(parallel.PostAsync("/api/auth/refresh", null), parallel.PostAsync("/api/auth/refresh", null));
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.OK)); Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Unauthorized));
        using var successful = JsonDocument.Parse(await results.Single(r => r.IsSuccessStatusCode).Content.ReadAsStringAsync());
        parallel.DefaultRequestHeaders.Authorization = new("Bearer", successful.RootElement.GetProperty("accessToken").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await parallel.GetAsync("/api/auth/me")).StatusCode);
    }
    [SqlServerFact]
    public async Task AdministratorOperationsProtectRolesLastAdministratorAndRevokeDeactivatedUsers()
    {
        using var candidate = fixture.Browser(); var email = Email(); var id = await RegisteredIdAsync(candidate, email);
        await AuthenticationFixture.AccessAsync(candidate, email, Password);
        Assert.Equal(HttpStatusCode.Forbidden, (await candidate.GetAsync("/api/admin/users")).StatusCode);
        using var admin = fixture.Browser(); await AuthenticationFixture.AccessAsync(admin, "admin@example.test", "Synthetic-Admin-Password123!");
        var users = await admin.GetAsync("/api/admin/users?page=1&pageSize=100&search=" + Uri.EscapeDataString(email)); users.EnsureSuccessStatusCode();
        var serialized = await users.Content.ReadAsStringAsync(); Assert.DoesNotContain("passwordHash", serialized); Assert.DoesNotContain("securityStamp", serialized);
        using var me = JsonDocument.Parse(await admin.GetStringAsync("/api/auth/me")); var adminId = me.RootElement.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync("/api/admin/users/" + adminId + "/status", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync("/api/admin/users/" + adminId + "/role", new { role = "CommissionMember" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync("/api/admin/users/" + id + "/role", new { role = "Administrator" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync("/api/admin/users/" + id + "/status", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await candidate.GetAsync("/api/auth/me")).StatusCode);
        var commissionEmail = Email(); var response = await admin.PostAsJsonAsync("/api/admin/users/commission", new { firstName = "Test", lastName = "Commission", email = commissionEmail, password = Password });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("CommissionMember", result.RootElement.GetProperty("roles")[0].GetString()); Assert.Equal("Test", result.RootElement.GetProperty("firstName").GetString());
        var commissionId = result.RootElement.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync("/api/admin/users/" + commissionId + "/role", new { role = "Administrator" })).StatusCode);
        // Restore the privileged account to keep this fixture's last-administrator invariant stable.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync("/api/admin/users/" + commissionId + "/role", new { role = "CommissionMember" })).StatusCode);
    }
    [SqlServerFact]
    public async Task PasswordResetIsSingleUseAndPasswordChangesRevokeAllSessions()
    {
        using var browser = fixture.Browser(); var email = Email(); await RegisteredIdAsync(browser, email);
        await AuthenticationFixture.AccessAsync(browser, email, Password);
        await AuthenticationFixture.CsrfAsync(browser); // An authenticated CSRF token is identity-bound.
        Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsJsonAsync("/api/auth/change-password", new { currentPassword = Password, newPassword = Password + "2", confirmPassword = Password + "2" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me")).StatusCode);
        browser.DefaultRequestHeaders.Authorization = null; await AuthenticationFixture.CsrfAsync(browser);
        Assert.Equal(HttpStatusCode.Accepted, (await browser.PostAsJsonAsync("/api/auth/forgot-password", new { email })).StatusCode);
        var payloads = await Task.WhenAll(Directory.GetFiles(fixture.Outbox).Select(path => File.ReadAllTextAsync(path)));
        using var delivery = payloads.Select(payload => JsonDocument.Parse(payload)).Single(x => x.RootElement.GetProperty("email").GetString() == email);
        var token = delivery.RootElement.GetProperty("token").GetString();
        var reset = new { email, token, newPassword = Password + "3", confirmPassword = Password + "3" };
        Assert.Equal(HttpStatusCode.NoContent, (await browser.PostAsJsonAsync("/api/auth/reset-password", reset)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync("/api/auth/reset-password", reset)).StatusCode);
        await AuthenticationFixture.AccessAsync(browser, email, Password + "3");
    }
    [SqlServerFact]
    public async Task AllServicesValidateSignatureIssuerAudienceExpiryAndLiveSession()
    {
        using var browser = fixture.Browser(); var email = Email(); await RegisteredIdAsync(browser, email);
        var access = await AuthenticationFixture.AccessAsync(browser, email, Password);
        using var admission = fixture.Admission.CreateClient(new() { BaseAddress = new Uri("https://localhost") }); using var ranking = fixture.Ranking.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        foreach (var client in new[] { browser, admission, ranking })
        {
            client.DefaultRequestHeaders.Authorization = null;
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/test/session")).StatusCode);
            client.DefaultRequestHeaders.Authorization = new("Bearer", access);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/test/session")).StatusCode);
            foreach (var invalid in new[] { InvalidJwt(access, "issuer"), InvalidJwt(access, "audience"), InvalidJwt(access, "expiry"), InvalidJwt(access, "signature") })
            {
                client.DefaultRequestHeaders.Authorization = new("Bearer", invalid);
                Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/test/session")).StatusCode);
            }
        }
        browser.DefaultRequestHeaders.Authorization = null;
        await browser.PostAsync("/api/auth/logout", null);
        foreach (var client in new[] { admission, ranking })
        { client.DefaultRequestHeaders.Authorization = new("Bearer", access); Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/test/session")).StatusCode); }
    }
    private string InvalidJwt(string original, string changed)
    {
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(original);
        using var wrong = RSA.Create(2048);
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(changed == "issuer" ? "wrong" : "EduApply.Tests",
            changed == "audience" ? "wrong" : "EduApply.Tests.Api", jwt.Claims.Where(x => x.Type is not ("exp" or "nbf" or "iss" or "aud")),
            DateTime.UtcNow.AddMinutes(-20), changed == "expiry" ? DateTime.UtcNow.AddMinutes(-10) : DateTime.UtcNow.AddMinutes(5),
            new SigningCredentials(new RsaSecurityKey(changed == "signature" ? wrong : fixture.Key) { CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false } }, SecurityAlgorithms.RsaSha256)));
    }
    private IdentityDbContext IdentityDb() => new(new DbContextOptionsBuilder<IdentityDbContext>().UseSqlServer(fixture.IdentityConnection).Options);
}
