using EduApply.ServiceDefaults;
namespace EduApply.Admission.BLL.Administration;
public interface ICampaignAdministrationService
{
    Task<PageResponse<CampaignResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct);
    Task<CampaignResponse> GetAsync(int id, CancellationToken ct);
    Task<CampaignResponse> CreateAsync(CreateCampaignRequest request, CancellationToken ct);
    Task<CampaignResponse> UpdateAsync(int id, UpdateCampaignRequest request, CancellationToken ct);
    Task<CampaignResponse> ActivateAsync(int id, ConfigurationRevisionRequest request, CancellationToken ct);
    Task<CampaignResponse> ArchiveAsync(int id, ConfigurationRevisionRequest request, CancellationToken ct);
}
