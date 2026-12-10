using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Administration;
public sealed class UpdateStageRequest : CreateStageRequest
{
    [Required, StringLength(16)] public string RowVersion { get; init; } = "";
}
