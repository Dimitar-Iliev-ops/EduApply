using EduApply.Admission.API;
using EduApply.Admission.BLL;
using EduApply.ServiceDefaults;

if (await ContainerHealthProbe.TryRunAsync(args)) return;
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
builder.Services.AddServiceDefaults(builder.Configuration);
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow;
    options.JsonSerializerOptions.Converters.Add(new UtcDateTimeOffsetConverter());
});
builder.Services.AddAdmissionBusiness(builder.Configuration);
var app = builder.Build();
if (args.Contains("--migrate"))
{
    try { await app.Services.MigrateAdmissionDatabaseAsync(builder.Configuration, CancellationToken.None); }
    catch (Exception exception) { app.Logger.LogError("Owning database initialization failed ({FailureType}).", exception.GetType().Name); Environment.ExitCode = 1; }
    return;
}
app.UseServiceDefaults("admission");
// Temporary compatibility aliases share the same implementation; remove after gateway/client cutover.
app.MapGet("/api/applications/health", () => Results.Ok(new HealthResponse("applications", "ok")));
app.MapGet("/api/catalog/health", () => Results.Ok(new HealthResponse("catalog", "ok")));
app.Run();
