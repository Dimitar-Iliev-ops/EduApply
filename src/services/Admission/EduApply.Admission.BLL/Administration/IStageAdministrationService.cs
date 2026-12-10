using EduApply.ServiceDefaults;
namespace EduApply.Admission.BLL.Administration;
public interface IStageAdministrationService
{
    Task<PageResponse<StageResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct);
    Task<StageResponse> GetAsync(int id, CancellationToken ct);
    Task<StageResponse> CreateAsync(CreateStageRequest request, CancellationToken ct);
    Task<StageResponse> UpdateAsync(int id, UpdateStageRequest request, CancellationToken ct);
}
