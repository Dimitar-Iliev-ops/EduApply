using EduApply.ServiceDefaults;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddServiceDefaults();
builder.Services.AddHealthChecks().AddCheck("routing-not-configured", () =>
    Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Unhealthy("Routing is configured in Phase 03."), tags: ["ready"]);
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
var app = builder.Build();
app.UseServiceDefaults("gateway");
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/internal", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    await next(context);
});
// No catch-all routes are configured. Internal APIs cannot be reached through this host.
app.MapReverseProxy();
app.Run();
