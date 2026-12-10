using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Catalog;
public sealed class PublicCatalogQuery
{
    [Range(1,int.MaxValue)] public int Page { get; set; } = 1;
    [Range(1,100)] public int PageSize { get; set; } = 20;
    [StringLength(150)] public string? Search { get; set; }
    [StringLength(16)] public string SortBy { get; set; } = "name";
    public bool Descending { get; set; }
    [Range(1,int.MaxValue)] public int? CampaignId { get; set; }
    [Range(1,int.MaxValue)] public int? SchoolId { get; set; }
}
