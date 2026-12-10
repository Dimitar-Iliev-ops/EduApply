using EduApply.ServiceDefaults;
namespace EduApply.Admission.BLL.Administration;
public interface IProgramAdministrationService
{
    Task<PageResponse<ProgramResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct);
    Task<ProgramResponse> GetAsync(int id, CancellationToken ct);
    Task<ProgramResponse> CreateAsync(CreateProgramRequest request, CancellationToken ct);
    Task<ProgramResponse> UpdateAsync(int id, UpdateProgramRequest request, CancellationToken ct);
}
