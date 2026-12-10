using EduApply.ServiceDefaults;
using EduApply.Admission.BLL.Communication;
using EduApply.Admission.DAL;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Admission.BLL;
public static class DependencyInjection
{
    public static Task MigrateAdmissionDatabaseAsync(this IServiceProvider provider, IConfiguration configuration, CancellationToken cancellationToken) =>
        DatabaseInitializer.InitializeAsync(configuration, cancellationToken);

    public static IServiceCollection AddAdmissionBusiness(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAdmissionPersistence(configuration);
        services.AddScoped<CandidateProfileStore>();
        services.AddScoped<Profiles.ICandidateProfileService, Profiles.CandidateProfileService>();
        services.AddScoped<DemoCatalogReader>();
        services.AddScoped<ICampaignCatalogService, CampaignCatalogService>();
        services.AddInternalClient<IIdentityLookupClient, IdentityLookupClient>(configuration, "Identity");
        services.AddInternalClient<IRankingResultsClient, RankingResultsClient>(configuration, "Ranking");
        return services;
    }
}
