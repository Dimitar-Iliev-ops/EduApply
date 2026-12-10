namespace EduApply.Admission.BLL.Administration;
public sealed record CampaignResponse(int Id, string Name, int AcademicYearStart, string AdmissionInformation, string Status, DateTimeOffset? ConfigurationLockedUtc, string RowVersion);
