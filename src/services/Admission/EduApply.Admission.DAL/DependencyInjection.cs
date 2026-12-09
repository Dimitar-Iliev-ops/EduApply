using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
namespace EduApply.Admission.DAL;
public static class DependencyInjection
{
    public static IServiceCollection AddAdmissionPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AdmissionDatabaseOptions>().Bind(configuration.GetSection("Database"))
            .ValidateDataAnnotations().ValidateOnStart();
        services.AddDbContext<AdmissionDbContext>((provider, options) =>
        {
            var database = provider.GetRequiredService<IOptions<AdmissionDatabaseOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(database.ConnectionString))
                options.UseSqlServer(database.ConnectionString, sql => sql.CommandTimeout(database.CommandTimeoutSeconds));
        });
        services.AddHealthChecks().AddCheck<DatabaseReadinessCheck>("admission-database", tags: ["ready"], timeout: TimeSpan.FromSeconds(3));
        return services;
    }
}
