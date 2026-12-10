using System.ComponentModel.DataAnnotations;

namespace EduApply.ServiceDefaults;

public sealed class InternalApiOptions
{
    // No implicit localhost target or credentials. Validate when the client is resolved.
    public Uri? BaseAddress { get; set; }
    [Range(1, 60)] public int TimeoutSeconds { get; set; } = 10;
    public string? BearerToken { get; set; }
    public string? ServerCertificateSha256 { get; set; }
}
