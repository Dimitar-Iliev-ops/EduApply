using EduApply.ServiceDefaults;
namespace EduApply.Admission.BLL.Administration;
public interface ISchoolAdministrationService
{
    Task<PageResponse<SchoolResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct);
    Task<SchoolResponse> GetAsync(int id, CancellationToken ct);
    Task<SchoolResponse> CreateAsync(CreateSchoolRequest request, CancellationToken ct);
    Task<SchoolResponse> UpdateAsync(int id, UpdateSchoolRequest request, CancellationToken ct);
}
