using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
namespace EduApply.ServiceDefaults.Security;

public static class SecurityExtensions
{
    public static IServiceCollection AddPlatformSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IRequestActor, RequestActor>();
        services.AddInternalClient<IAccessSessionValidator, RemoteSessionValidator>(configuration, "SessionValidation");
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            SecurityKey? key = null;
            if (!string.IsNullOrWhiteSpace(configuration["Authentication:PublicKeyBase64"]))
            {
                var rsa = RSA.Create();
                rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(configuration["Authentication:PublicKeyBase64"]!), out _);
                key = new RsaSecurityKey(rsa);
            }
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true, IssuerSigningKey = key,
                ValidateIssuer = true, ValidIssuer = configuration["Authentication:Issuer"],
                ValidateAudience = true, ValidAudience = configuration["Authentication:Audience"],
                ValidateLifetime = true, RequireExpirationTime = true, RequireSignedTokens = true,
                ValidAlgorithms = [SecurityAlgorithms.RsaSha256], ClockSkew = TimeSpan.FromSeconds(15),
                NameClaimType = "sub", RoleClaimType = "role"
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    try
                    {
                    var user = context.Principal!;
                    var subject = user.FindFirst("sub")?.Value;
                    if (subject is null || !int.TryParse(user.FindFirst("sv")?.Value, out var version)
                        || !Guid.TryParse(user.FindFirst("sid")?.Value, out var session)
                        || !await context.HttpContext.RequestServices.GetRequiredService<IAccessSessionValidator>()
                            .IsValidAsync(subject, version, session, context.HttpContext.RequestAborted))
                        context.Fail("The user session is no longer active.");
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException)
                    {
                        context.Fail("Identity session validation is unavailable.");
                    }
                }
            };
        }).AddScheme<AuthenticationSchemeOptions, InternalCredentialHandler>(InternalCredentialHandler.SchemeName, _ => { });
        services.AddAuthorization(options =>
        {
            foreach (var role in new[] { "Candidate", "CommissionMember", "Administrator" })
                options.AddPolicy(role, policy => policy.RequireAuthenticatedUser().RequireRole(role));
            foreach (var scope in new[] { "admission.profiles.provision", "admission.eligibility.read", "ranking.scores.preview", "admission.ranking.snapshot", "identity.sessions.read", "identity.users.lookup" })
                options.AddPolicy(scope, policy => policy.AddAuthenticationSchemes(InternalCredentialHandler.SchemeName)
                    .RequireAuthenticatedUser().RequireClaim("scope", scope));
        });
        return services;
    }
}
