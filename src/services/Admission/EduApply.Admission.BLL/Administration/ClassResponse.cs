namespace EduApply.Admission.BLL.Administration;
public sealed record ClassResponse(int Id, int CampaignId, int SchoolId, int ProgramId, string Code, string Name, string Description, int Capacity, bool IsActive, int ScoreFormulaId, int? EligibilitySubjectId, decimal? MinimumEligibilityScore, string RowVersion);
