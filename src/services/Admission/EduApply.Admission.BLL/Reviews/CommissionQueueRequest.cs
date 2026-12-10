using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Reviews;
public sealed class CommissionQueueRequest
{
    [Range(1,int.MaxValue)] public int Page { get; set; }=1;
    [Range(1,100)] public int PageSize { get; set; }=20;
    [Range(1,int.MaxValue)] public int? CampaignId { get; set; }
    [Range(1,int.MaxValue)] public int? StageId { get; set; }
    [StringLength(32)] public string? Status { get; set; }
    public DateTimeOffset? SubmittedFromUtc { get; set; }
    public DateTimeOffset? SubmittedToUtc { get; set; }
    [StringLength(141)] public string? CandidateName { get; set; }
    [Range(1,long.MaxValue)] public long? RegistrationNumber { get; set; }
    [StringLength(450)] public string? ReviewerId { get; set; }
    [StringLength(100)] public string? Search { get; set; }
    [Required,StringLength(32)] public string SortBy { get; set; }="submittedUtc";
    public bool Descending { get; set; }=true;
}
