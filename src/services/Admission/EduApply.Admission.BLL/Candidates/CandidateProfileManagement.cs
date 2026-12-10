using EduApply.Admission.BLL.Administration;
using EduApply.Admission.DAL;
using EduApply.Admission.DAL.Applications;
namespace EduApply.Admission.BLL.Candidates;
public sealed class CandidateProfileManagement(CandidateAccess access,CandidateApplicationStore store,CandidateProfileStore provisioning,TimeProvider time) : ICandidateProfileManagement
{
    public async Task<CandidateProfileResponse> GetAsync(CancellationToken ct)
    {
        var account=await access.AccountAsync(ct);
        var profile=await store.ProfileAsync(access.Subject,ct) ?? await provisioning.ProvisionAsync(access.Subject,account.FirstName+" "+account.LastName,ct);
        return new(profile.Id,account.SubjectId,account.FirstName,account.LastName,account.Email,account.PhoneNumber,profile.DateOfBirth,profile.City,profile.AddressLine,Convert.ToBase64String(profile.RowVersion));
    }
    public async Task<CandidateProfileResponse> UpdateAsync(UpdateCandidateProfileRequest request,CancellationToken ct)
    {
        ConfigurationGuard.Validate(request); _=await GetAsync(ct);
        await access.WriteAsync(async ()=>
        {
            var profile=ConfigurationGuard.Found(await store.ProfileAsync(access.Subject,ct)); ConfigurationGuard.Revision(profile.RowVersion,request.RowVersion);
            if (request.DateOfBirth is not { } birth || birth.Year<1900 || birth>DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime))
                throw new EduApply.ServiceDefaults.Security.ApiFailureException(400,"invalid_birth_date","Use a valid birth date from 1900 through today.");
            profile.DateOfBirth=birth; profile.City=ConfigurationGuard.Name(request.City); profile.AddressLine=ConfigurationGuard.Name(request.AddressLine); profile.Revision++;
            return profile;
        },ct);
        return await GetAsync(ct);
    }
}
