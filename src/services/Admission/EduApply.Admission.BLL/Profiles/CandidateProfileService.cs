using System.ComponentModel.DataAnnotations;
using EduApply.Admission.DAL;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Profiles;
public sealed class CandidateProfileService(CandidateProfileStore store, IRequestActor actor) : ICandidateProfileService
{
    public async Task<CandidateProfileResponse> ProvisionAsync(string subjectId, ProvisionCandidateProfileRequest request, CancellationToken ct)
    {
        actor.RequireScope("admission.profiles.provision");
        if (string.IsNullOrWhiteSpace(subjectId) || subjectId.Length > 450 || string.IsNullOrWhiteSpace(request.FullName)
            || !Validator.TryValidateObject(request, new ValidationContext(request), [], true))
            throw new ApiFailureException(400, "invalid_profile", "A valid identity subject and full name are required.");
        try
        {
            var profile = await store.ProvisionAsync(subjectId, request.FullName.Trim(), ct);
            return new(profile.Id, profile.IdentitySubjectId);
        }
        catch (InvalidOperationException exception) when (exception.Message == "profile_payload_conflict")
        { throw new ApiFailureException(409, "profile_payload_conflict", "An existing profile has different provisioning data."); }
    }
}
