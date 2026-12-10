using EduApply.ServiceDefaults;
namespace EduApply.Admission.BLL.Administration;
public interface IFormulaAdministrationService
{
    Task<PageResponse<FormulaResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct);
    Task<FormulaResponse> GetAsync(int id, CancellationToken ct);
    Task<FormulaResponse> CreateAsync(CreateFormulaRequest request, CancellationToken ct);
    Task<FormulaResponse> UpdateAsync(int id, UpdateFormulaRequest request, CancellationToken ct);
    Task<FormulaResponse> SetStatusAsync(int id, FormulaStatusRequest request, CancellationToken ct);
}
