using EduApply.Ranking.BLL;
using EduApply.ServiceDefaults;

if (await ContainerHealthProbe.TryRunAsync(args)) return;
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
builder.Services.AddServiceDefaults(builder.Configuration);
builder.Services.AddControllers().AddJsonOptions(options=>options.JsonSerializerOptions.UnmappedMemberHandling=System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow);
builder.Services.AddRankingBusiness(builder.Configuration);
var app = builder.Build();
if (args.Contains("--migrate"))
{
    try { await app.Services.MigrateRankingDatabaseAsync(builder.Configuration, CancellationToken.None); }
    catch (Exception exception) { app.Logger.LogError("Owning database initialization failed ({FailureType}).", exception.GetType().Name); Environment.ExitCode = 1; }
    return;
}
app.UseServiceDefaults("ranking");
app.MapGet("/api/ranking/health", () => Results.Ok(new HealthResponse("ranking", "ok")));
app.Run();
