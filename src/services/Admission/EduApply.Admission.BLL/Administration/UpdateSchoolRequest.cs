using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Administration;
public sealed class UpdateSchoolRequest : CreateSchoolRequest
{
    [Required, StringLength(16)] public string RowVersion { get; init; } = "";
}
