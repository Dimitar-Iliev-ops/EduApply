using EduApply.Ranking.BLL;
using EduApply.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
builder.Services.AddServiceDefaults();
builder.Services.AddRankingBusiness(builder.Configuration);
var app = builder.Build();
app.UseServiceDefaults("ranking");
app.MapGet("/api/ranking/health", () => Results.Ok(new HealthResponse("ranking", "ok")));
app.Run();
