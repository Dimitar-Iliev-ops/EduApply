using EduApply.ServiceDefaults.Security;
using EduApply.ServiceDefaults;
using EduApply.Gateway;
using Yarp.ReverseProxy.Model;
if (await ContainerHealthProbe.TryRunAsync(args)) return;
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
builder.Services.AddServiceDefaults(builder.Configuration);
builder.Services.AddHttpClient<GatewayReadinessCheck>(http => http.Timeout = TimeSpan.FromSeconds(3))
    .ConfigurePrimaryHttpMessageHandler(() =>
    {
        var handler = new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(2) };
        handler.SslOptions.RemoteCertificateValidationCallback = CertificateTrust.Pinned(builder.Configuration.GetSection("GatewayTls").GetChildren()
            .Select(section => section["CertificateSha256"] ?? ""));
        return handler;
    });
builder.Services.AddHealthChecks().AddCheck<GatewayReadinessCheck>("upstreams", tags: ["ready"], timeout: TimeSpan.FromSeconds(4));
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .ConfigureHttpClient((context, handler) =>
    {
        handler.UseProxy = false;
        handler.SslOptions.RemoteCertificateValidationCallback = CertificateTrust.Pinned([builder.Configuration[$"GatewayTls:{context.ClusterId}:CertificateSha256"] ?? ""]);
    });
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
    if (!context.Request.IsHttps && (context.Request.Path.StartsWithSegments("/api/auth")
        || context.Request.Path.StartsWithSegments("/api/v1/identity")
        || route?.Config.Metadata?.GetValueOrDefault("RequiresAuthentication") == "true"))
    {
        await Results.Problem(statusCode: 400, title: "HTTPS is required.").ExecuteAsync(context);
        return;
    }
    if (route?.Config.Metadata?.GetValueOrDefault("RequiresAuthentication") == "true" && context.User.Identity?.IsAuthenticated != true)
    {
        await Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Authentication is required.")
            .ExecuteAsync(context);
        return;
    }
    await next(context);
});
app.MapReverseProxy();
app.Run();
