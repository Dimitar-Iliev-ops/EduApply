using System.ComponentModel.DataAnnotations;
namespace EduApply.Identity.DAL;
public sealed class IdentityDatabaseOptions
{
    public string? ConnectionString { get; set; }
    [Range(1, 60)] public int CommandTimeoutSeconds { get; set; } = 10;
}
