using EduApply.ServiceDefaults;
using EduApply.Ranking.BLL.Communication;
using EduApply.Ranking.DAL;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Ranking.BLL;
public static class DependencyInjection
{
    public static Task MigrateRankingDatabaseAsync(this IServiceProvider provider, IConfiguration configuration, CancellationToken cancellationToken) =>
        DatabaseInitializer.InitializeAsync(configuration, cancellationToken);

    public static IServiceCollection AddRankingBusiness(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRankingPersistence(configuration);
        Scoring.ScoringRegistration.AddScoreCalculation(services);
        services.AddInternalClient<IAdmissionEligibilityClient,AdmissionEligibilityClient>(configuration,"Admission");
        services.AddInternalClient<IAdmissionInputsClient, AdmissionInputsClient>(configuration, "Admission");
        return services;
    }
}
