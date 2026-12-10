namespace EduApply.Admission.BLL.Profiles;
public interface ICandidateProfileService
{
    Task<CandidateProfileResponse> ProvisionAsync(string subjectId, ProvisionCandidateProfileRequest request, CancellationToken ct);
}
