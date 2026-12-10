using System.Net;
using System.Net.Http.Json;
using EduApply.Identity.API;
using EduApply.Identity.BLL.Initialization;
using EduApply.Identity.DAL;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Integration.Tests;
public sealed class IdentitySecurityEdgeTests : IClassFixture<AuthenticationFixture>
{
    private readonly AuthenticationFixture fixture;
    public IdentitySecurityEdgeTests(AuthenticationFixture fixture) => this.fixture = fixture;
    [Fact]
    public async Task SensitiveEndpointsRequireHttpsAndRateLimitWithProblemDetails()
    {
        await using var host = new WebApplicationFactory<IdentityApiMarker>().WithWebHostBuilder(builder => builder.UseEnvironment("Development")
            .ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string,string?>
            {
                ["Database:ConnectionString"] = "", ["RateLimits:authentication"] = "2",
                ["InternalApis:Admission:BaseAddress"] = "https://unused.test/",
                ["InternalApis:Admission:BearerToken"] = new string('a',64)
            })));
        using var insecure = host.CreateClient(new() { AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.BadRequest, (await insecure.GetAsync("/api/auth/csrf")).StatusCode);
        using var browser = host.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        // The rejected HTTP request also consumes a rate-limit permit.
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/auth/csrf")).StatusCode);
        var response = await browser.GetAsync("/api/auth/csrf");
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.Contains("Retry-After"));
        Assert.True(response.Headers.Contains("X-Correlation-ID"));
    }
    [SqlServerFact]
    public async Task LegacyRoleMergePreservesMembershipClaimsPasswordAndLogin()
    {
        string userId; string originalHash;
        using (var scope = fixture.Identity.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
            Assert.True((await roles.CreateAsync(new ApplicationRole { Name = "Applicant" })).Succeeded);
            Assert.True((await roles.CreateAsync(new ApplicationRole { Name = "Committee" })).Succeeded);
            var legacy = (await roles.FindByNameAsync("Committee"))!;
            Assert.True((await roles.AddClaimAsync(legacy, new("legacy_evidence", "preserved"))).Succeeded);
            var user = new ApplicationUser { UserName = "legacy@example.test", Email = "legacy@example.test", RegistrationCompleted = true };
            Assert.True((await users.CreateAsync(user, "Synthetic-Legacy-Password123!")).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, "Committee")).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, "CommissionMember")).Succeeded);
            userId = user.Id; originalHash = user.PasswordHash!;
            await scope.ServiceProvider.GetRequiredService<IdentityInitialization>().InitializeAsync(CancellationToken.None);
            await scope.ServiceProvider.GetRequiredService<IdentityInitialization>().InitializeAsync(CancellationToken.None);
        }
        await using (var db = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>().UseSqlServer(fixture.IdentityConnection).Options))
        {
            Assert.Equal(3, await db.Roles.CountAsync());
            Assert.Equal(originalHash, (await db.Users.SingleAsync(u => u.Id == userId)).PasswordHash);
            var roleId = (await db.Roles.SingleAsync(r => r.Name == "CommissionMember")).Id;
            Assert.Equal(1, await db.UserRoles.CountAsync(r => r.UserId == userId && r.RoleId == roleId));
            Assert.True(await db.RoleClaims.AnyAsync(c => c.RoleId == roleId && c.ClaimType == "legacy_evidence"));
        }
        using var browser = fixture.Browser();
        await AuthenticationFixture.AccessAsync(browser, "legacy@example.test", "Synthetic-Legacy-Password123!");
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.GetAsync("/api/admin/users")).StatusCode);
    }
    [SqlServerFact]
    public async Task ResetTokensExpireAndProductionNeverSeedsDevelopmentCredentials()
    {
        await using var host = fixture.Identity.WithWebHostBuilder(builder => builder.UseEnvironment("Production")
            .ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string,string?>
            {
                ["DevelopmentAccounts:Administrator:Email"] = "must-not-be-seeded@example.test",
                ["DevelopmentAccounts:Administrator:Password"] = "Synthetic-Production-Test123!"
            })).ConfigureServices(services => services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromSeconds(1))));
        string resetToken;
        using (var scope = host.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IdentityInitialization>().InitializeAsync(CancellationToken.None);
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.Null(await users.FindByEmailAsync("must-not-be-seeded@example.test"));
            resetToken = await users.GeneratePasswordResetTokenAsync((await users.FindByEmailAsync("admin@example.test"))!);
        }
        await Task.Delay(TimeSpan.FromMilliseconds(1200));
        using (var scope = host.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var result = await users.ResetPasswordAsync((await users.FindByEmailAsync("admin@example.test"))!, resetToken, "Synthetic-Changed-Password123!");
            Assert.False(result.Succeeded);
        }
    }
}
