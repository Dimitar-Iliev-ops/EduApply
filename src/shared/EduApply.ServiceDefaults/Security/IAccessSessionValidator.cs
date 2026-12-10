namespace EduApply.ServiceDefaults.Security;

public interface IAccessSessionValidator
{
    Task<bool> IsValidAsync(string subject, int version, Guid sessionId, CancellationToken cancellationToken);
}
