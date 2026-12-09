using EduApply.ServiceDefaults;
using EduApply.Ranking.BLL.Communication;
using EduApply.Ranking.DAL;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Ranking.BLL;
public static class DependencyInjection
{
    public static IServiceCollection AddRankingBusiness(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRankingPersistence(configuration);
        services.AddInternalClient<IAdmissionInputsClient, AdmissionInputsClient>(configuration, "Admission");
        return services;
    }
}
