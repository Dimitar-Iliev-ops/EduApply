using EduApply.Identity.BLL.Authentication;
using EduApply.Identity.DAL;
using EduApply.ServiceDefaults.Security;
using Microsoft.AspNetCore.Identity;
namespace EduApply.Identity.BLL.Administration;
public sealed class UserAdministrationService(UserManager<ApplicationUser> users, IdentityStore store,
    AuthenticationService authentication, IRequestActor actor) : IUserAdministrationService
{
    public async Task<UserPageResponse> ListAsync(int page, int pageSize, string? search, bool? active, CancellationToken ct, string? role = null)
    {
        actor.RequireRole("Administrator");
        if (page < 1 || pageSize is < 1 or > 100 || search?.Length > 254)
            throw new ApiFailureException(400, "invalid_pagination", "Page must be positive, pageSize 1–100, and search at most 254 characters.");
        if (role is not (null or "Candidate" or "CommissionMember" or "Administrator"))
            throw new ApiFailureException(400, "invalid_role", "Select a recognized admission role.");
        var result = await store.ListAsync(page, pageSize, search, active, ct, role?.ToUpperInvariant());
        var items = new List<UserResponse>();
        foreach (var user in result.Users) items.Add(await authentication.ResponseAsync(user, ct));
        return new(items, result.Total, page, pageSize);
    }
    public async Task<UserResponse> GetAsync(string id, CancellationToken ct)
    {
        actor.RequireRole("Administrator");
        return await authentication.ResponseAsync(await FindAsync(id, ct), ct);
    }
    public async Task<UserResponse> CreateCommissionAsync(CreateCommissionRequest request, CancellationToken ct)
    {
        actor.RequireRole("Administrator"); InputValidation.Check(request);
        if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
            throw new ApiFailureException(400, "invalid_name", "Names are required.");
        return await store.LockedAsync("registration:" + TokenIssuer.Hash(users.NormalizeEmail(request.Email.Trim())), async () =>
        {
            if (await users.FindByEmailAsync(request.Email.Trim()) is not null)
                throw new ApiFailureException(409, "duplicate_email", "An account with this email already exists.");
            var user = new ApplicationUser { UserName = request.Email.Trim(), Email = request.Email.Trim(), RegistrationCompleted = true };
            InputValidation.IdentityResult(await users.CreateAsync(user, request.Password));
            InputValidation.IdentityResult(await users.AddToRoleAsync(user, "CommissionMember"));
            store.AddProfile(new UserProfile { UserId = user.Id, FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(), ProvisionedUtc = DateTimeOffset.UtcNow });
            store.Audit(user.Id, "commission_created", true);
            await store.SaveAsync(ct);
            return await authentication.ResponseAsync(user, ct);
        }, ct);
    }
    public Task SetStatusAsync(string id, SetUserStatusRequest request, CancellationToken ct)
    {
        actor.RequireRole("Administrator");
        return MutateAsync(id, async user =>
        {
            if (user.IsActive && !request.IsActive) await GuardLastAdministratorAsync(user, ct);
            user.IsActive = request.IsActive;
        }, "account_status_changed", ct);
    }
    public Task SetRoleAsync(string id, SetUserRoleRequest request, CancellationToken ct)
    {
        actor.RequireRole("Administrator"); InputValidation.Check(request);
        if (request.Role is not ("CommissionMember" or "Administrator"))
            throw new ApiFailureException(400, "invalid_role", "Privileged accounts may be assigned CommissionMember or Administrator.");
        return MutateAsync(id, async user =>
        {
            var roles = await users.GetRolesAsync(user);
            if (roles.Contains("Candidate")) throw new ApiFailureException(409, "candidate_role_fixed", "Candidate accounts cannot be converted into privileged accounts.");
            if (roles.Contains("Administrator") && request.Role != "Administrator") await GuardLastAdministratorAsync(user, ct);
            InputValidation.IdentityResult(await users.RemoveFromRolesAsync(user, roles));
            InputValidation.IdentityResult(await users.AddToRoleAsync(user, request.Role));
        }, "account_role_changed", ct);
    }
    private async Task MutateAsync(string id, Func<ApplicationUser, Task> action, string audit, CancellationToken ct)
    {
        // Every privileged mutation uses the same lock, then the per-user session lock.
        await store.LockedAsync("privileged-administration", async () =>
        {
            await store.AcquireLockAsync("user:" + id, ct);
            var user = await FindAsync(id, ct);
            await action(user); user.AuthVersion++;
            await store.RevokeUserAsync(id, ct); store.Audit(id, audit, true); return true;
        }, ct);
    }
    private async Task GuardLastAdministratorAsync(ApplicationUser user, CancellationToken ct)
    {
        if (user.IsActive && user.RegistrationCompleted && await users.IsInRoleAsync(user, "Administrator")
            && await store.ActiveAdministratorCountAsync(ct) <= 1)
            throw new ApiFailureException(409, "last_administrator", "The last active administrator must be retained.");
    }
    private async Task<ApplicationUser> FindAsync(string id, CancellationToken ct) =>
        await store.UserAsync(id, ct) ?? throw new ApiFailureException(404, "user_not_found", "The user was not found.");
}
