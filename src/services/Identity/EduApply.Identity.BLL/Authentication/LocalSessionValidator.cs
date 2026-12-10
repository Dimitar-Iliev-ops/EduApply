using EduApply.Identity.DAL;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Identity.BLL.Authentication;
public sealed class LocalSessionValidator(IdentityStore store) : IAccessSessionValidator
{
    public Task<bool> IsValidAsync(string subject, int version, Guid sessionId, CancellationToken ct) =>
        store.IsSessionActiveAsync(subject, version, sessionId, ct);
}
