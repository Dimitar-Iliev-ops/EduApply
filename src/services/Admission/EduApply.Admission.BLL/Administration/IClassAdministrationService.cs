using EduApply.ServiceDefaults;
namespace EduApply.Admission.BLL.Administration;
public interface IClassAdministrationService
{
    Task<PageResponse<ClassResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct);
    Task<ClassResponse> GetAsync(int id, CancellationToken ct);
    Task<ClassResponse> CreateAsync(CreateClassRequest request, CancellationToken ct);
    Task<ClassResponse> UpdateAsync(int id, UpdateClassRequest request, CancellationToken ct);
}
