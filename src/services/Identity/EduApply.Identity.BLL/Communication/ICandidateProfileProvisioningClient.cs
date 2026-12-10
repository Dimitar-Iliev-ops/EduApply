namespace EduApply.Identity.BLL.Communication;
public interface ICandidateProfileProvisioningClient
{
    Task<CandidateProfileResponse> ProvisionAsync(string subjectId, ProvisionCandidateProfileRequest request, CancellationToken cancellationToken = default);
}
