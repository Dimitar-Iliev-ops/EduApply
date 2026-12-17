using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;

namespace EduApply.Integration.Tests;

public sealed class GatewayUpstream : IAsyncDisposable
{
    private readonly WebApplication app;
    public string Address => app.Urls.Single();
    private GatewayUpstream(WebApplication app) => this.app = app;
    public static async Task<GatewayUpstream> StartAsync(bool ready = true)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var app = builder.Build();
        app.MapGet("/health/ready", () => Results.StatusCode(ready ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable));
        app.Map("/{**path}", (HttpContext context) => Results.Json(new
        {
            path = context.Request.Path.Value,
            method = context.Request.Method,
            correlation = context.Request.Headers["X-Correlation-ID"].ToString()
        }));
        await app.StartAsync();
        return new(app);
    }
    public ValueTask DisposeAsync() => app.DisposeAsync();
}
