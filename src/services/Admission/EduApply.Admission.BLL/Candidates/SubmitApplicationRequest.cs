using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Candidates;
public sealed class SubmitApplicationRequest
{
    [Required, StringLength(16)] public string RowVersion { get; init; } = "";
    public Guid RequestId { get; init; }
}
