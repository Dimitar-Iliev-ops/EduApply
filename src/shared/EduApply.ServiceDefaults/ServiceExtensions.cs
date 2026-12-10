using EduApply.ServiceDefaults.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EduApply.ServiceDefaults;

public static class ServiceExtensions
{
    public static IServiceCollection AddServiceDefaults(this IServiceCollection services, Microsoft.Extensions.Configuration.IConfiguration? configuration = null)
    {
        services.Configure<Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions>(options =>
            options.Limits.MaxRequestBodySize = 10 * 1024 * 1024);
        services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
                | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            foreach (var address in configuration?.GetSection("Forwarding:KnownProxies").GetChildren()
                ?? Enumerable.Empty<Microsoft.Extensions.Configuration.IConfigurationSection>())
                options.KnownProxies.Add(System.Net.IPAddress.Parse(address.Value!));
        });
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
            context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.TraceIdentifier);
        services.AddExceptionHandler<ApiExceptionHandler>();
        services.AddPlatformSecurity(configuration ?? new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        services.AddControllers(); // [ApiController] applies DataAnnotations validation and ValidationProblemDetails.
        services.AddOpenApi("v1",options=>options.AddOperationTransformer<ApiSecurityOperationTransformer>());
        services.AddHealthChecks().AddCheck("process", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy(), ["live"]);
        return services;
    }

    public static WebApplication UseServiceDefaults(this WebApplication app, string serviceName, bool rateLimiting = false)
    {
        app.UseForwardedHeaders();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        if (rateLimiting) app.UseRateLimiter();
        app.Use(async (context, next) =>
        {
            var action = context.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>();
            if (action is not null && !context.Request.IsHttps
                && (context.Request.Path.StartsWithSegments("/internal")
                    || context.Request.Path.StartsWithSegments("/api/auth")
                    || context.Request.Path.StartsWithSegments("/api/v1/identity")
                    || context.GetEndpoint()!.Metadata.GetOrderedMetadata<Microsoft.AspNetCore.Authorization.IAuthorizeData>().Count > 0))
            {
                await Results.Problem(statusCode: 400, title: "HTTPS is required.").ExecuteAsync(context);
                return;
            }
            await next(context);
        });
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = check => check.Tags.Contains("live") });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
        app.MapGet("/health", () => Results.Ok(new HealthResponse(serviceName, "ok")));
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.UseSwaggerUI(options =>
            {
                if (serviceName == "gateway")
                    foreach (var owner in new[] { "identity", "admission", "ranking" })
                        options.SwaggerEndpoint($"/docs/{owner}/openapi.json", owner);
                else options.SwaggerEndpoint("/openapi/v1.json", serviceName);
            });
        }
        return app;
    }
}
