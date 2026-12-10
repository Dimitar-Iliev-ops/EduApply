using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Administration;
public sealed class ConfigurationListRequest
{
    [Range(1,int.MaxValue)] public int Page { get; set; } = 1;
    [Range(1,100)] public int PageSize { get; set; } = 20;
    [StringLength(150)] public string? Search { get; set; }
    [StringLength(16)] public string SortBy { get; set; } = "name";
    public bool Descending { get; set; }
    public bool? Active { get; set; }
    [Range(1,int.MaxValue)] public int? CampaignId { get; set; }
    [Range(1,int.MaxValue)] public int? SchoolId { get; set; }
    [StringLength(16)] public string? Status { get; set; }
    public Guid? DefinitionId { get; set; }
}
