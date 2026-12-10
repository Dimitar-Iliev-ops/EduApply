namespace EduApply.Admission.BLL.Administration;
public sealed record SubjectResponse(int Id, string Code, string Name, decimal MinimumScore, decimal MaximumScore, string ResultType, bool IsActive, string RowVersion);
