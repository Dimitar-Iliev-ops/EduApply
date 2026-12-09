using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EduApply.Data.Entities;

public sealed class Preference
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public int ApplicationId { get; set; }
    public Application Application { get; set; } = null!;
    public int SchoolClassId { get; set; }
    public SchoolClass SchoolClass { get; set; } = null!;
    public int Priority { get; set; }
}
