using EduApply.ServiceDefaults;
using EduApply.Identity.BLL.Communication;
using EduApply.Identity.DAL;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Identity.BLL;
public static class DependencyInjection
{
    public static Task MigrateIdentityDatabaseAsync(this IServiceProvider provider, IConfiguration configuration, CancellationToken cancellationToken) =>
        DatabaseInitializer.InitializeAsync(configuration, cancellationToken);

    public static IServiceCollection AddIdentityBusiness(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentityPersistence(configuration);
        services.AddInternalClient<ICandidateProfileProvisioningClient, CandidateProfileProvisioningClient>(configuration, "Admission");
        return services;
    }
}
