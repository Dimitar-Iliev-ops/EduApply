namespace EduApply.Admission.BLL.Administration;
public sealed record FormulaResponse(int Id, Guid DefinitionId, int Version, string Name, string Description, string StrategyKey, decimal MaximumScore, int DecimalPlaces, string RoundingMode, bool IsActive, IReadOnlyList<FormulaComponentResponse> Components, string RowVersion);
