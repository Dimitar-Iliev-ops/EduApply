using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Administration;

public class CreateFormulaRequest
{
    [Required, StringLength(150)] public string Name { get; init; } = "";
    [StringLength(2000)] public string? Description { get; init; }
    [Required, StringLength(50)] public string StrategyKey { get; init; } = "";
    [Required,StringLength(20)] public string StrategyVersion {get;init;}="1";
    [Required,StringLength(30)] public string PolicyVersion {get;init;}="FinalOnly-v1";
    [Range(1,int.MaxValue)] public int? EntranceSubjectId {get;init;}
    [Range(typeof(decimal),"0","1000")] public decimal? MinimumEntranceScore {get;init;}
    [Range(typeof(decimal),"0.0001","1000000")] public decimal MaximumScore { get; init; }
    [Range(0,4)] public int DecimalPlaces { get; init; } = 2;
    [Required, StringLength(20)] public string RoundingMode { get; init; } = "ToEven";
    public bool IsActive { get; init; } = true;
    [Required, MinLength(1), MaxLength(32)] public List<ScoreFormulaComponentRequest> Components { get; init; } = [];
}
