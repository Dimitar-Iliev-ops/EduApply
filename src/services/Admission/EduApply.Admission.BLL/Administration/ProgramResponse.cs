namespace EduApply.Admission.BLL.Administration;
public sealed record ProgramResponse(int Id, int SchoolId, string Code, string Name, string Description, string Specialty, string StudyProfile, bool IsActive, string RowVersion);
