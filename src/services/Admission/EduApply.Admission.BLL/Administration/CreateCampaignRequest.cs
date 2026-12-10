using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Administration;

public class CreateCampaignRequest
{
    [Required, StringLength(150)] public string Name { get; init; } = "";
    [Range(2000,2200)] public int AcademicYearStart { get; init; }
    [StringLength(2000)] public string? AdmissionInformation { get; init; }
}
