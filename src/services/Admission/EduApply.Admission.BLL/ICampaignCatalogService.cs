using EduApply.ServiceDefaults;
namespace EduApply.Admission.BLL;
public interface ICampaignCatalogService
{
    Task<PageResponse<CampaignSummary>> ListPageAsync(PageRequest page, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CampaignSummary>> ListAsync(CancellationToken cancellationToken = default);
}
