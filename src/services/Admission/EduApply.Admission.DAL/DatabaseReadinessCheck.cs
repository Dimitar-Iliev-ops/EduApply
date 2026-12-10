using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL;
public sealed class DatabaseReadinessCheck(AdmissionDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (db.Database.ProviderName is null) return HealthCheckResult.Unhealthy("Service database is not configured.");
        if (!await db.Database.CanConnectAsync(cancellationToken)) return HealthCheckResult.Unhealthy("Service database is unavailable.");
        return (await db.Database.GetPendingMigrationsAsync(cancellationToken)).Any()
            ? HealthCheckResult.Unhealthy("Service migrations are pending.") : HealthCheckResult.Healthy();
    }
}
