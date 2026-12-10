using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Administration;

public class CreateClassRequest
{
    [Range(1,int.MaxValue)] public int CampaignId { get; init; }
    [Range(1,int.MaxValue)] public int SchoolId { get; init; }
    [Range(1,int.MaxValue)] public int ProgramId { get; init; }
    [Required, StringLength(32)] public string Code { get; init; } = "";
    [Required, StringLength(150)] public string Name { get; init; } = "";
    [StringLength(2000)] public string? Description { get; init; }
    [Range(1,1000)] public int Capacity { get; init; }
    [Range(1,int.MaxValue)] public int ScoreFormulaId { get; init; }
    public bool IsActive { get; init; } = true;
    [Range(1,int.MaxValue)] public int? EligibilitySubjectId { get; init; }
    [Range(typeof(decimal),"0","1000")] public decimal? MinimumEligibilityScore { get; init; }
}
