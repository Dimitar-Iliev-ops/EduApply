using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EduApply.Data.Entities;

public sealed class ExamResult
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public Application Application { get; set; } = null!;
    [MaxLength(50)] public string Subject { get; set; } = "";
    public decimal Points { get; set; }
}
