using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EduApply.Data.Entities;

public sealed class SchoolClass
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public Campaign Campaign { get; set; } = null!;
    [MaxLength(150)] public string Name { get; set; } = "";
    public int Capacity { get; set; }
    public int ScoreFormulaId { get; set; }
    public ScoreFormula ScoreFormula { get; set; } = null!;
}
