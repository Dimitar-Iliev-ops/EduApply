using EduApply.ServiceDefaults;
using EduApply.Gateway;
using Yarp.ReverseProxy.Model;
if (await ContainerHealthProbe.TryRunAsync(args)) return;
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
builder.Services.AddServiceDefaults(builder.Configuration);
builder.Services.AddHttpClient<GatewayReadinessCheck>(http => http.Timeout = TimeSpan.FromSeconds(3))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(2) });
builder.Services.AddHealthChecks().AddCheck<GatewayReadinessCheck>("upstreams", tags: ["ready"], timeout: TimeSpan.FromSeconds(4));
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
    var route = context.GetEndpoint()?.Metadata.GetMetadata<RouteModel>();
    if (route?.Config.Metadata?.GetValueOrDefault("RequiresAuthentication") == "true")
    {
        // Phase 04 replaces this fail-closed boundary with JWT validation and role policies.
        // A bearer header alone must never grant access before that integration exists.
        await Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Authentication is required.")
            .ExecuteAsync(context);
        return;
    }
    await next(context);
});
app.MapReverseProxy();
app.Run();
