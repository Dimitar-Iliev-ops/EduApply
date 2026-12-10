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
    private static WebApplicationFactory<T> Host<T>() where T : class => new WebApplicationFactory<T>()
        .WithWebHostBuilder(builder => builder.UseEnvironment("Development").ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string,string?> { ["Database:ConnectionString"] = "" })));

    [Fact]
    public async Task AllHostsStartAndDistinguishLivenessFromReadiness()
    {
        await CheckHost<IdentityApiMarker>(); await CheckHost<AdmissionApiMarker>();
        await CheckHost<RankingApiMarker>(); await CheckHost<GatewayApiMarker>();
    }
    private static async Task CheckHost<T>() where T:class
    {
        await using var host=Host<T>(); using var client=host.CreateClient();
        Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable,(await client.GetAsync("/health/ready")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync("/internal/v1/ranking-inputs")).StatusCode);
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
        using var page=JsonDocument.Parse(await client.GetStringAsync("/api/v1/admission/campaigns?page=2&pageSize=1"));
        Assert.Equal(0,page.RootElement.GetProperty("items").GetArrayLength());
        Assert.Equal(1,page.RootElement.GetProperty("totalCount").GetInt64());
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
