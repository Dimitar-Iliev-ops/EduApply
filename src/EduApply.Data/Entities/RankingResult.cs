using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EduApply.Data.Entities;

public sealed class RankingResult
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public int AdmissionStageId { get; set; }
    public AdmissionStage AdmissionStage { get; set; } = null!;
    public int ApplicationId { get; set; }
    public Application Application { get; set; } = null!;
    public int SchoolClassId { get; set; }
    public SchoolClass SchoolClass { get; set; } = null!;
    public decimal Score { get; set; }
    public int Position { get; set; }
}
