namespace EduApply.Admission.BLL.Administration;
public sealed record FormulaComponentResponse(int SubjectId, string SubjectCode, string SubjectName, string ResultType, decimal MinimumScore, decimal MaximumScore, int Sequence, decimal Coefficient, bool IsRequired);
