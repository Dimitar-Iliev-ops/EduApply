using EduApply.Identity.BLL.Communication;
using EduApply.Identity.DAL;
using Microsoft.Extensions.Logging;
namespace EduApply.Identity.BLL.Authentication;
public sealed class ProfileProvisioner(IdentityStore store, ICandidateProfileProvisioningClient admission,
    ILogger<ProfileProvisioner> logger) : IProfileProvisioner
{
    public async Task<bool> ProvisionAsync(string userId, CancellationToken ct)
    {
        var profile = await store.ProfileAsync(userId, ct) ?? throw new InvalidOperationException("Missing identity profile.");
        if (profile.ProvisionedUtc.HasValue) return true;
        profile.LastProvisionAttemptUtc = DateTimeOffset.UtcNow;
        await store.SaveAsync(ct);
        try
        {
            var response = await admission.ProvisionAsync(userId, new(profile.FirstName + " " + profile.LastName), ct);
            if (response.IdentitySubjectId != userId) throw new HttpRequestException("Admission returned a mismatched identity.");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or Microsoft.Extensions.Options.OptionsValidationException)
        {
            logger.LogWarning("Candidate provisioning remains pending ({FailureType}).", exception.GetType().Name);
            return false;
        }
        // Serialize with account mutations; a deactivated account is never reactivated by recovery.
        return await store.LockedAsync("user:" + userId, async () =>
        {
            var user = await store.UserAsync(userId, ct) ?? throw new InvalidOperationException("Missing pending user.");
            await store.ReloadAsync(user, ct);
            profile.ProvisionedUtc = DateTimeOffset.UtcNow;
            user.RegistrationCompleted = true;
            store.Audit(userId, "registration_completed", true);
            return true;
        }, ct);
    }
    public async Task RecoverAsync(CancellationToken ct)
    {
        foreach (var id in await store.PendingUsersAsync(ct)) await ProvisionAsync(id, ct);
    }
}
