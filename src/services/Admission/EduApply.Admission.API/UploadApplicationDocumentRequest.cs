using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.API;
public sealed class UploadApplicationDocumentRequest
{
    [Required, StringLength(16)] public string RowVersion { get; set; } = "";
    [Required, StringLength(32)] public string Category { get; set; } = "";
    [Required] public IFormFile File { get; set; } = null!;
}
