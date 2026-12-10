using EduApply.Admission.BLL.Administration;
namespace EduApply.Admission.BLL.Catalog;
public sealed record PublicCampaignResponse(int Id, string Name, string SchoolYear, string AdmissionInformation, IReadOnlyList<PublicStageResponse> Stages, bool IsDemo = false);
