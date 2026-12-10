using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
namespace EduApply.Admission.BLL.Candidates;
public sealed class DocumentStorageWorker(IServiceScopeFactory scopes,IConfiguration configuration,ILogger<DocumentStorageWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if(string.IsNullOrWhiteSpace(configuration["Documents:RootPath"])||string.IsNullOrWhiteSpace(configuration["Database:ConnectionString"])) return;
        using var timer=new PeriodicTimer(TimeSpan.FromHours(1));
        while(await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            { using var scope=scopes.CreateScope(); await scope.ServiceProvider.GetRequiredService<DocumentStorageReconciler>().SweepAsync(stoppingToken); }
            catch(Exception exception) when(!stoppingToken.IsCancellationRequested)
            { logger.LogWarning("Protected storage reconciliation will retry ({FailureType}).",exception.GetType().Name); }
        }
    }
}
