namespace EduApply.Admission.BLL.Candidates;
public sealed record ApplicationScorePreviewInput(int ApplicationId, long ApplicationRevision, int ClassId, int FormulaVersionId, Guid FormulaDefinitionId, int FormulaVersion, string StrategyKey, IReadOnlyList<ExamResultResponse> Components);
