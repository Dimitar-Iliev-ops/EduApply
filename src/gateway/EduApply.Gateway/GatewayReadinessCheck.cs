using Microsoft.Extensions.Diagnostics.HealthChecks;
using Yarp.ReverseProxy.Configuration;
namespace EduApply.Gateway;
public sealed class GatewayReadinessCheck(IProxyConfigProvider configuration, HttpClient http) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var proxy = configuration.GetConfig();
        if (proxy.Routes.Count == 0) return HealthCheckResult.Unhealthy("No public routes configured.");
        var owners = new[] { "identity", "admission", "ranking" };
        var addresses = owners.Select(owner => proxy.Clusters.SingleOrDefault(cluster => cluster.ClusterId == owner)
            ?.Destinations?.Values.SingleOrDefault()?.Address).ToArray();
        if (addresses.Any(string.IsNullOrWhiteSpace)) return HealthCheckResult.Unhealthy("A service destination is missing.");
        try
        {
            var results = await Task.WhenAll(addresses.Select(async address =>
            {
                using var response = await http.GetAsync(new Uri(new Uri(address!), "health/ready"), cancellationToken);
                return response.IsSuccessStatusCode;
            }));
            return results.All(success => success) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("A service is not ready.");
        }
        catch (HttpRequestException) { return HealthCheckResult.Unhealthy("A service is unavailable."); }
        catch (OperationCanceledException) { return HealthCheckResult.Unhealthy("Service readiness timed out."); }
    }
}
