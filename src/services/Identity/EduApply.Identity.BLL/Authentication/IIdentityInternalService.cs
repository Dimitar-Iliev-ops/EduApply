namespace EduApply.Identity.BLL.Authentication;
public interface IIdentityInternalService
{
    Task<IdentityLookupResponse?> LookupAsync(string subjectId, CancellationToken ct);
}
