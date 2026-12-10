using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
using EduApply.Identity.BLL.Communication;
using EduApply.Identity.BLL.Authentication;
using EduApply.Identity.BLL.Administration;
using EduApply.Identity.BLL.Initialization;
using EduApply.Identity.DAL;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Identity.BLL;
public static class DependencyInjection
{
    public static async Task MigrateIdentityDatabaseAsync(this IServiceProvider provider, IConfiguration configuration, CancellationToken ct)
    {
        await DatabaseInitializer.InitializeAsync(configuration, ct);
        using var scope = provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IdentityInitialization>().InitializeAsync(ct);
    }
    public static IServiceCollection AddIdentityBusiness(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentityPersistence(configuration);
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 12;
            options.Password.RequireDigit = true; options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true; options.Password.RequireNonAlphanumeric = true;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.MaxFailedAccessAttempts = 5; options.Lockout.AllowedForNewUsers = true;
        }).AddRoles<ApplicationRole>().AddEntityFrameworkStores<IdentityDbContext>().AddDefaultTokenProviders();
        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromMinutes(30));
        services.AddScoped<IdentityStore>();
        services.AddScoped<IdentityInitialization>();
        services.AddScoped<TokenIssuer>();
        services.AddScoped<AuthenticationService>();
        services.AddScoped<IAuthenticationService>(sp => sp.GetRequiredService<AuthenticationService>());
        services.AddScoped<IUserAdministrationService, UserAdministrationService>();
        services.AddScoped<IIdentityInternalService, IdentityInternalService>();
        services.AddScoped<IProfileProvisioner, ProfileProvisioner>();
        services.AddScoped<IPasswordResetDelivery, PasswordResetDelivery>();
        services.AddScoped<IAccessSessionValidator, LocalSessionValidator>();
        services.AddHostedService<ProvisioningRecoveryWorker>();
        services.AddInternalClient<ICandidateProfileProvisioningClient, CandidateProfileProvisioningClient>(configuration, "Admission");
        return services;
    }
}
