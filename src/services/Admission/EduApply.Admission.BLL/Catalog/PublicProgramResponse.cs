using EduApply.Admission.BLL.Administration;
namespace EduApply.Admission.BLL.Catalog;
public sealed record PublicProgramResponse(int Id, int SchoolId, string Code, string Name, string Description, string Specialty, string StudyProfile);
