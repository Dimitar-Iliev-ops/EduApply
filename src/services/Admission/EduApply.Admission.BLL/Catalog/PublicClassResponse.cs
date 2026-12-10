using EduApply.Admission.BLL.Administration;
namespace EduApply.Admission.BLL.Catalog;
public sealed record PublicClassResponse(int Id, int CampaignId, int SchoolId, string SchoolName, int ProgramId, string ProgramName, string Code, string Name, string Description, int Capacity, int? EligibilitySubjectId, decimal? MinimumEligibilityScore, PublicFormulaResponse Formula);
