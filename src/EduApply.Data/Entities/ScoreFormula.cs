using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EduApply.Data.Entities;

public sealed class ScoreFormula
{
    public int Id { get; set; }
    [MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(50)] public string StrategyKey { get; set; } = "WeightedExams";
    public decimal BulgarianWeight { get; set; }
    public decimal MathematicsWeight { get; set; }
}
