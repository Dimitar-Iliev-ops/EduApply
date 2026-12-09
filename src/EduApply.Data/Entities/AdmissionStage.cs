using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EduApply.Data.Entities;

public sealed class AdmissionStage
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public Campaign Campaign { get; set; } = null!;
    public int Number { get; set; }
    public DateTime ApplicationsOpenUtc { get; set; }
    public DateTime ApplicationsCloseUtc { get; set; }
    public DateTime RankingUtc { get; set; }
    public DateTime EnrollmentCloseUtc { get; set; }
}
