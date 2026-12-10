using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Candidates;
public sealed class ReplacePreferencesRequest
{
    [Required, StringLength(16)] public string RowVersion { get; init; } = "";
    [Required, MaxLength(100)] public List<int> ClassIds { get; init; } = [];
}
