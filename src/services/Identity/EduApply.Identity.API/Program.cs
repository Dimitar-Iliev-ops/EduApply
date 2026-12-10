using EduApply.Identity.API.Security;
using EduApply.Identity.BLL;
using EduApply.ServiceDefaults;

if (await ContainerHealthProbe.TryRunAsync(args)) return;
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
builder.Services.AddServiceDefaults(builder.Configuration);
builder.Services.AddIdentityApiSecurity(builder.Configuration);
builder.Services.AddIdentityBusiness(builder.Configuration);
var app = builder.Build();
if (args.Contains("--migrate"))
{
    try { await app.Services.MigrateIdentityDatabaseAsync(builder.Configuration, CancellationToken.None); }
    catch (Exception exception) { app.Logger.LogError("Owning database initialization failed ({FailureType}).", exception.GetType().Name); Environment.ExitCode = 1; }
    return;
}
app.UseRateLimiter();
app.UseServiceDefaults("identity");
app.MapGet("/api/identity/health", () => Results.Ok(new HealthResponse("identity", "ok")));
app.Run();
