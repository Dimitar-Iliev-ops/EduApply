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
        services.AddScoped<Execution.IRankingEngine,Execution.DeferredAcceptanceEngine>();
        services.AddSingleton<Execution.RankingPriorityComparer>();
        services.AddScoped<EduApply.Ranking.DAL.Execution.RankingStore>();
        services.AddScoped<Management.IRankingManagement,Management.RankingManagement>();
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<TimeProvider>(services,TimeProvider.System);
        services.AddInternalClient<RankingInputs.IRankingSnapshotClient,RankingInputs.RankingSnapshotClient>(configuration,"Snapshots");
        Scoring.ScoringRegistration.AddScoreCalculation(services);
        services.AddInternalClient<IAdmissionEligibilityClient,AdmissionEligibilityClient>(configuration,"Admission");
        return services;
    }
}
