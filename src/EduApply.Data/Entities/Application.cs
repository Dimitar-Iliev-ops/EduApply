using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EduApply.Data.Entities;

public sealed class Application
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public Campaign Campaign { get; set; } = null!;
    public int ApplicantId { get; set; }
    public Applicant Applicant { get; set; } = null!;
    public ApplicationStatus Status { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedUtc { get; set; }
    [MaxLength(1000)] public string? ReviewComment { get; set; }
    [Timestamp] public byte[] RowVersion { get; set; } = [];
    public ICollection<Preference> Preferences { get; set; } = new List<Preference>();
}
