using System.Threading.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
namespace EduApply.Identity.API.Security;
public static class IdentityApiSecurity
{
    public static IServiceCollection AddIdentityApiSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers().AddJsonOptions(options => options.JsonSerializerOptions.UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow);
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.Name = "__Host-EduApply.Csrf";
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.HttpOnly = true; options.Cookie.SameSite = SameSiteMode.Strict; options.Cookie.Path = "/";
        });
        services.AddScoped<CsrfValidationFilter>();
        var protection = services.AddDataProtection().SetApplicationName("EduApply.Identity");
        if (configuration["DataProtection:KeyDirectory"] is { Length: > 0 } directory)
        {
            protection.PersistKeysToFileSystem(new DirectoryInfo(directory));
            if (configuration["DataProtection:CertificatePath"] is { Length: > 0 } certificate)
                protection.ProtectKeysWithCertificate(System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadPkcs12FromFile(certificate, configuration["DataProtection:CertificatePassword"]));
        }
        services.AddRateLimiter(options =>
        {
            foreach (var (name, limit) in new[] { ("authentication", 20), ("password-reset", 5) })
                options.AddPolicy(name, context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = configuration.GetValue<int?>("RateLimits:" + name) ?? limit,
                        Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
            options.OnRejected = async (context, ct) =>
            {
                context.HttpContext.Response.StatusCode = 429;
                context.HttpContext.Response.Headers.RetryAfter = "60";
                await Results.Problem(statusCode: 429, title: "Too many requests. Please retry later.").ExecuteAsync(context.HttpContext);
            };
        });
        return services;
    }
}
