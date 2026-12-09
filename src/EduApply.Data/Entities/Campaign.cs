using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EduApply.Data.Entities;

public sealed class Campaign
{
    public int Id { get; set; }
    [MaxLength(150)] public string Name { get; set; } = "";
    public int SchoolYear { get; set; }
    public bool IsActive { get; set; }
    public ICollection<AdmissionStage> Stages { get; set; } = new List<AdmissionStage>();
    public ICollection<SchoolClass> Classes { get; set; } = new List<SchoolClass>();
}
