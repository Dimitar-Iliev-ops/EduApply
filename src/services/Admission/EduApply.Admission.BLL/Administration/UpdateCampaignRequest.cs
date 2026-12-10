using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Administration;
public sealed class UpdateCampaignRequest : CreateCampaignRequest
{
    [Required, StringLength(16)] public string RowVersion { get; init; } = "";
}
