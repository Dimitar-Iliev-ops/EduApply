using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EduApply.Data.Entities;

public sealed class Enrollment
{
    public int Id { get; set; }
    public int RankingResultId { get; set; }
    public RankingResult RankingResult { get; set; } = null!;
    public EnrollmentStatus Status { get; set; }
    public DateTime? ConfirmedUtc { get; set; }
}
