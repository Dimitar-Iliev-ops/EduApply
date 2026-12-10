namespace EduApply.Admission.BLL.Candidates;
public interface ICandidateProfileManagement
{
    Task<CandidateProfileResponse> GetAsync(CancellationToken ct);
    Task<CandidateProfileResponse> UpdateAsync(UpdateCandidateProfileRequest request,CancellationToken ct);
}
