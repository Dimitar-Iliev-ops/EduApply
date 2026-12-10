using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
namespace EduApply.Ranking.DAL;
public static class DependencyInjection
{
    public static IServiceCollection AddRankingPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RankingDatabaseOptions>().Bind(configuration.GetSection("Database"))
            .ValidateDataAnnotations().ValidateOnStart();
        services.AddDbContext<RankingDbContext>((provider, options) =>
        {
            var database = provider.GetRequiredService<IOptions<RankingDatabaseOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(database.ConnectionString))
                options.UseSqlServer(database.ConnectionString, sql => sql.CommandTimeout(database.CommandTimeoutSeconds));
        });
        services.AddHealthChecks().AddCheck<DatabaseReadinessCheck>("ranking-database", tags: ["ready"], timeout: TimeSpan.FromSeconds(3));
        return services;
    }
}
