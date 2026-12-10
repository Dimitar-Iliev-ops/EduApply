namespace EduApply.Admission.BLL.Communication;
public interface IIdentityLookupClient
{
    Task<IdentityLookupResponse> GetAsync(string subjectId, CancellationToken cancellationToken = default);
}
