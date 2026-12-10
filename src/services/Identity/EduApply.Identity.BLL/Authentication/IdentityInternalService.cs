using EduApply.Identity.DAL;
using Microsoft.AspNetCore.Identity;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Identity.BLL.Authentication;
public sealed class IdentityInternalService(IdentityStore store, UserManager<ApplicationUser> users, IRequestActor actor) : IIdentityInternalService
{
    public async Task<IdentityLookupResponse?> LookupAsync(string subjectId, CancellationToken ct)
    {
        actor.RequireScope("identity.users.lookup");
        var user = await store.UserAsync(subjectId, ct);
        if (user is null) return null;
        var profile = await store.ProfileAsync(subjectId,ct);
        return new(user.Id,user.IsActive,(await users.GetRolesAsync(user)).ToArray(),profile?.FirstName ?? "",profile?.LastName ?? "",user.Email ?? "",user.PhoneNumber);
    }
}
