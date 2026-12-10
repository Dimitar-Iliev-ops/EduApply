using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Candidates;
public sealed class ApplicationRevisionRequest
{
    [Required, StringLength(16)] public string RowVersion { get; init; } = "";
}
