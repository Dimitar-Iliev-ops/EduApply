using EduApply.Admission.BLL.Administration;
namespace EduApply.Admission.BLL.Catalog;
public sealed record PublicSubjectResponse(int Id, string Code, string Name, decimal MinimumScore, decimal MaximumScore, string ResultType);
