using EduApply.Identity.API;
using EduApply.Admission.API;
using EduApply.Ranking.API;
using EduApply.Gateway;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Text.Json;
namespace EduApply.Integration.Tests;
public sealed class ServiceHostTests
{
    private static WebApplicationFactory<T> Host<T>(string? upstream = null) where T : class => new WebApplicationFactory<T>()
        .WithWebHostBuilder(builder => builder.UseEnvironment("Development").ConfigureAppConfiguration((_, configuration) =>
        {
            var settings = new Dictionary<string, string?> { ["Database:ConnectionString"] = "" };
            if (upstream is not null)
                foreach (var owner in new[] { "identity", "admission", "ranking" })
                    settings[$"ReverseProxy:Clusters:{owner}:Destinations:service:Address"] = upstream;
            configuration.AddInMemoryCollection(settings);
        }));

    [Fact]
    public async Task OpenApiDistinguishesUserAndScopedServiceAuthorization()
    {
        await using var host=Host<AdmissionApiMarker>();using var client=host.CreateClient();
        using var schema=JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
        var document=schema.RootElement;var schemes=document.GetProperty("components").GetProperty("securitySchemes");
        Assert.Equal("bearer",schemes.GetProperty("Bearer").GetProperty("scheme").GetString());
        Assert.Equal("JWT",schemes.GetProperty("Bearer").GetProperty("bearerFormat").GetString());
        Assert.Equal("Opaque credential",schemes.GetProperty("InternalService").GetProperty("bearerFormat").GetString());
        var paths=document.GetProperty("paths");
        Assert.True(paths.GetProperty("/api/commission/applications").GetProperty("get").GetProperty("security")[0].TryGetProperty("Bearer",out _));
        Assert.True(paths.GetProperty("/api/candidates/me").GetProperty("get").GetProperty("security")[0].TryGetProperty("Bearer",out _));
        Assert.True(paths.GetProperty("/internal/v1/ranking-eligibility").GetProperty("get").GetProperty("security")[0].TryGetProperty("InternalService",out _));
        Assert.True(paths.GetProperty("/internal/v1/ranking-inputs").GetProperty("post").GetProperty("security")[0].TryGetProperty("InternalService",out _));
        Assert.False(paths.GetProperty("/api/v1/admission/campaigns").GetProperty("get").TryGetProperty("security",out _));
    }
    [Fact]
    public async Task AllHostsStartAndDistinguishLivenessFromReadiness()
    {
        await CheckHost<IdentityApiMarker>(); await CheckHost<AdmissionApiMarker>();
        await CheckHost<RankingApiMarker>();
        await using var unavailableOwner = await GatewayUpstream.StartAsync(ready: false);
        await CheckHost<GatewayApiMarker>(unavailableOwner.Address);
    }
    private static async Task CheckHost<T>(string? upstream = null) where T:class
    {
        await using var host=Host<T>(upstream); using var client=host.CreateClient(new() {BaseAddress=new Uri("https://localhost")});
        Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.GetAsync("/health/ready")).StatusCode);
        if(typeof(T)==typeof(AdmissionApiMarker))
            Assert.Equal(HttpStatusCode.Unauthorized,(await client.PostAsync("/internal/v1/ranking-inputs",new StringContent("{}",System.Text.Encoding.UTF8,"application/json"))).StatusCode);
        else Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync("/internal/v1/ranking-inputs")).StatusCode);
        var schema=await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK,schema.StatusCode);
    }
    [Fact]
    public async Task CatalogCompatibilityPaginationAndErrorsHaveActualContracts()
    {
        await using var host=Host<AdmissionApiMarker>(); using var client=host.CreateClient();
        using var old=JsonDocument.Parse(await client.GetStringAsync("/api/catalog/campaigns"));
        Assert.Equal(JsonValueKind.Array,old.RootElement.ValueKind);
        Assert.True(old.RootElement[0].GetProperty("isDemo").GetBoolean());
        Assert.Equal(2,old.RootElement[0].GetProperty("programs").GetArrayLength());
        // Operational versioned data never silently falls back to demo campaigns.
        Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.GetAsync("/api/v1/admission/campaigns?page=2&pageSize=1")).StatusCode);
        using var request=new HttpRequestMessage(HttpMethod.Get,"/api/v1/admission/campaigns?page=0");
        request.Headers.Add("X-Correlation-ID","test-correlation-01");
        var error=await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest,error.StatusCode);
        Assert.Equal("application/problem+json",error.Content.Headers.ContentType?.MediaType);
        Assert.Equal("test-correlation-01",error.Headers.GetValues("X-Correlation-ID").Single());
        using var problem=JsonDocument.Parse(await error.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.TryGetProperty("errors",out _));
        Assert.Equal("test-correlation-01",problem.RootElement.GetProperty("correlationId").GetString());
    }
    [Fact]
    public async Task UnsafeCorrelationIdIsReplaced()
    {
        await using var host=Host<IdentityApiMarker>();using var client=host.CreateClient();
        client.DefaultRequestHeaders.Add("X-Correlation-ID","invalid correlation!");
        var result=await client.GetAsync("/health");
        Assert.NotEqual("invalid correlation!",result.Headers.GetValues("X-Correlation-ID").Single());
    }
}
