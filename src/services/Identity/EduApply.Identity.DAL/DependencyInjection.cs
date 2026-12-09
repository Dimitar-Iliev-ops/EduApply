using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
namespace EduApply.Identity.DAL;
public static class DependencyInjection
{
    public static IServiceCollection AddIdentityPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<IdentityDatabaseOptions>().Bind(configuration.GetSection("Database"))
            .ValidateDataAnnotations().ValidateOnStart();
        services.AddDbContext<IdentityDbContext>((provider, options) =>
        {
            var database = provider.GetRequiredService<IOptions<IdentityDatabaseOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(database.ConnectionString))
                options.UseSqlServer(database.ConnectionString, sql => sql.CommandTimeout(database.CommandTimeoutSeconds));
        });
        services.AddHealthChecks().AddCheck<DatabaseReadinessCheck>("identity-database", tags: ["ready"], timeout: TimeSpan.FromSeconds(3));
        return services;
    }
}
