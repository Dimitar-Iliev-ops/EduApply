using EduApply.Gateway;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Text.Json;

namespace EduApply.Integration.Tests;

public sealed class GatewayRoutingTests
{
    private static WebApplicationFactory<GatewayApiMarker> Host(string address, string environment = "Development") =>
        new WebApplicationFactory<GatewayApiMarker>().WithWebHostBuilder(builder => builder.UseEnvironment(environment)
            .ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new[] { "identity", "admission", "ranking" }.ToDictionary(
                    owner => $"ReverseProxy:Clusters:{owner}:Destinations:service:Address", _ => (string?)address))));

    [Fact]
    public async Task PublicRoutesAndAuthAliasesForwardWithCorrelation()
    {
        await using var upstream = await GatewayUpstream.StartAsync();
        await using var host = Host(upstream.Address);
        using var client = host.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add("X-Correlation-ID", "gateway-routing-test");
        foreach (var path in new[] { "/api/catalog/campaigns", "/api/applications/health", "/api/ranking/health", "/api/v1/admission/campaigns" })
        {
            using var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(path, body.RootElement.GetProperty("path").GetString());
            Assert.Equal("gateway-routing-test", body.RootElement.GetProperty("correlation").GetString());
        }
        using var login = await client.PostAsync("/api/auth/login", null);
        using var loginBody = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        Assert.Equal("/api/v1/identity/login", loginBody.RootElement.GetProperty("path").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
    }

    [Fact]
    public async Task ProtectedAndInternalRoutesNeverReachAnAnonymousUpstream()
    {
        await using var upstream = await GatewayUpstream.StartAsync();
        await using var host = Host(upstream.Address);
        using var client = host.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Authorization = new("Bearer", "untrusted-test-token");
        foreach (var path in new[] { "/api/v1/admission/me/profile", "/api/v1/admission/reviews", "/api/v1/admission/admin/stages", "/api/v1/admission/campaigns/1/applications", "/api/v1/identity/commission-members", "/api/v1/ranking/runs" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/v1/admission/classes", null)).StatusCode);
        foreach (var path in new[] { "/internal/v1/ranking-inputs", "/INTERNAL/v1/identities/1" })
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/catalog/admin")).StatusCode);
    }

    [Fact]
    public async Task DocumentationIsDevelopmentOnly()
    {
        await using var upstream = await GatewayUpstream.StartAsync();
        await using (var development = Host(upstream.Address))
        {
            using var client = development.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/swagger/index.html")).StatusCode);
            using var doc = JsonDocument.Parse(await client.GetStringAsync("/docs/admission/openapi.json"));
            Assert.Equal("/openapi/v1.json", doc.RootElement.GetProperty("path").GetString());
        }
        await using var production = Host(upstream.Address, "Production");
        using var productionClient = production.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        foreach (var path in new[] { "/swagger/index.html", "/docs/admission/openapi.json", "/openapi/v1.json" })
            Assert.Equal(HttpStatusCode.NotFound, (await productionClient.GetAsync(path)).StatusCode);
    }
}
