using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Administration;
public sealed class FormulaStatusRequest
{
    [Required, StringLength(16)] public string RowVersion { get; init; } = "";
    public bool IsActive { get; init; }
}
