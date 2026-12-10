using EduApply.ServiceDefaults;
namespace EduApply.Admission.BLL.Administration;
public interface ISubjectAdministrationService
{
    Task<PageResponse<SubjectResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct);
    Task<SubjectResponse> GetAsync(int id, CancellationToken ct);
    Task<SubjectResponse> CreateAsync(CreateSubjectRequest request, CancellationToken ct);
    Task<SubjectResponse> UpdateAsync(int id, UpdateSubjectRequest request, CancellationToken ct);
}
