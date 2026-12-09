using EduApply.Identity.BLL;
using EduApply.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
builder.Services.AddServiceDefaults();
builder.Services.AddIdentityBusiness(builder.Configuration);
var app = builder.Build();
app.UseServiceDefaults("identity");
app.MapGet("/api/identity/health", () => Results.Ok(new HealthResponse("identity", "ok")));
app.Run();
