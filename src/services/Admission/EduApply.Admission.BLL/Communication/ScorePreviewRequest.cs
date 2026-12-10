using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Communication;
public sealed record ScorePreviewRequest([property: Required] string StrategyKey, [property: Required] string FormulaVersion, IReadOnlyDictionary<string, decimal> Parameters, IReadOnlyDictionary<string, decimal> Components);
