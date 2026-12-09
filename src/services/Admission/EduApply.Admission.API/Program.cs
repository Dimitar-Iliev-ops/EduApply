using EduApply.Admission.BLL;
using EduApply.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
builder.Services.AddServiceDefaults();
builder.Services.AddAdmissionBusiness(builder.Configuration);
var app = builder.Build();
app.UseServiceDefaults("admission");
// Temporary compatibility aliases share the same implementation; remove after gateway/client cutover.
app.MapGet("/api/applications/health", () => Results.Ok(new HealthResponse("applications", "ok")));
app.MapGet("/api/catalog/health", () => Results.Ok(new HealthResponse("catalog", "ok")));
app.Run();
