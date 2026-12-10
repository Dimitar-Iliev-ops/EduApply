using System.ComponentModel.DataAnnotations;
namespace EduApply.Ranking.BLL.Communication;
public sealed record FormulaConfigurationResponse(int ClassId, int Capacity, string StrategyKey, string FormulaVersion, IReadOnlyDictionary<string, decimal> Parameters);
