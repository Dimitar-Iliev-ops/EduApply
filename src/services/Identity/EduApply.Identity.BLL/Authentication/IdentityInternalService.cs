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
        return user is null ? null : new(user.Id, user.IsActive, (await users.GetRolesAsync(user)).ToArray());
    }
}
