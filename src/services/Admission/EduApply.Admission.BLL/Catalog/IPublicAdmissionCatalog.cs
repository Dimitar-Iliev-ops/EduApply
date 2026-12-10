using EduApply.ServiceDefaults;
namespace EduApply.Admission.BLL.Catalog;
public interface IPublicAdmissionCatalog
{
    Task<PageResponse<PublicCampaignResponse>> ListCampaignsAsync(PublicCatalogQuery query,CancellationToken ct);
    Task<PublicCampaignResponse> GetCampaignAsync(int id,CancellationToken ct);
    Task<PageResponse<PublicSchoolResponse>> ListSchoolsAsync(PublicCatalogQuery query,CancellationToken ct);
    Task<PublicSchoolResponse> GetSchoolAsync(int id,CancellationToken ct);
    Task<PageResponse<PublicProgramResponse>> ListProgramsAsync(PublicCatalogQuery query,CancellationToken ct);
    Task<PublicProgramResponse> GetProgramAsync(int id,CancellationToken ct);
    Task<PageResponse<PublicClassResponse>> ListClassesAsync(PublicCatalogQuery query,CancellationToken ct);
    Task<PublicClassResponse> GetClassAsync(int id,CancellationToken ct);
    Task<PageResponse<PublicFormulaResponse>> ListFormulasAsync(PublicCatalogQuery query,CancellationToken ct);
    Task<PublicFormulaResponse> GetFormulaAsync(int id,CancellationToken ct);
    Task<PageResponse<PublicSubjectResponse>> ListSubjectsAsync(PublicCatalogQuery query,CancellationToken ct);
    Task<PublicSubjectResponse> GetSubjectAsync(int id,CancellationToken ct);
}
