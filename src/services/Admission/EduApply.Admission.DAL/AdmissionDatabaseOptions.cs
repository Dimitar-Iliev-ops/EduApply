using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.DAL;
public sealed class AdmissionDatabaseOptions
{
    public string? ConnectionString { get; set; }
    [Range(1, 60)] public int CommandTimeoutSeconds { get; set; } = 10;
}
