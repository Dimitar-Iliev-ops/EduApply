using EduApply.Admission.BLL.Administration;
namespace EduApply.Admission.BLL.Catalog;
public sealed record PublicFormulaResponse(int Id, Guid DefinitionId, int Version, string Name, string Description, string StrategyKey, decimal MaximumScore, int DecimalPlaces, string RoundingMode, IReadOnlyList<FormulaComponentResponse> Components, string StrategyVersion="1", string PolicyVersion="FinalOnly-v1", int? EntranceSubjectId=null, decimal? MinimumEntranceScore=null);
