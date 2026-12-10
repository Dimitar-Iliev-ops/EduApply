using EduApply.Identity.DAL;
using EduApply.ServiceDefaults.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
namespace EduApply.Identity.BLL.Authentication;

public sealed class AuthenticationService(UserManager<ApplicationUser> users, IdentityStore store,
    IProfileProvisioner provisioner, TokenIssuer issuer, IRequestActor actor, IPasswordResetDelivery delivery,
    ILogger<AuthenticationService> logger) : IAuthenticationService
{
    public async Task<RegistrationResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        InputValidation.Check(request);
        if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
            throw new ApiFailureException(400, "invalid_name", "First and last names are required.");
        var email = request.Email.Trim();
        var id = await store.LockedAsync("registration:" + TokenIssuer.Hash(users.NormalizeEmail(email)), async () =>
        {
            var existing = await users.FindByEmailAsync(email);
            if (existing is not null)
            {
                // A failed distributed registration can be retried only by its password holder.
                if (!existing.RegistrationCompleted && existing.IsActive && await users.CheckPasswordAsync(existing, request.Password))
                    return existing.Id;
                throw new ApiFailureException(409, "duplicate_email", "An account with this email already exists.");
            }
            var user = new ApplicationUser { UserName = email, Email = email, PhoneNumber = request.PhoneNumber };
            InputValidation.IdentityResult(await users.CreateAsync(user, request.Password));
            InputValidation.IdentityResult(await users.AddToRoleAsync(user, "Candidate"));
            store.AddProfile(new UserProfile { UserId = user.Id, FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim() });
            store.Audit(user.Id, "registration_pending", true);
            return user.Id;
        }, ct);
        if (!await provisioner.ProvisionAsync(id, ct))
            throw new ApiFailureException(503, "registration_pending", "The account is pending candidate profile creation. Retry with the same credentials; recovery also runs automatically.");
        return new(id, "completed");
    }

    public async Task<SessionResult> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        InputValidation.Check(request);
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            // Run a real password hash verification for unknown users as well.
            var dummy = new ApplicationUser();
            var hasher = new PasswordHasher<ApplicationUser>();
            hasher.VerifyHashedPassword(dummy, hasher.HashPassword(dummy, "Timing-only-dummy-value!"), request.Password);
            store.Audit(null, "login", false); await store.SaveAsync(ct);
            throw InputValidation.InvalidCredentials();
        }
        var accepted = await store.LockedAsync("user:" + user.Id, async () =>
        {
            await store.ReloadAsync(user, ct);
            if (!user.IsActive || await users.IsLockedOutAsync(user)) { store.Audit(user.Id, "login", false); return false; }
            if (!await users.CheckPasswordAsync(user, request.Password))
            {
                InputValidation.IdentityResult(await users.AccessFailedAsync(user));
                store.Audit(user.Id, "login", false); return false;
            }
            InputValidation.IdentityResult(await users.ResetAccessFailedCountAsync(user));
            return true;
        }, ct);
        if (!accepted) throw InputValidation.InvalidCredentials();
        if (!user.RegistrationCompleted && !await provisioner.ProvisionAsync(user.Id, ct))
            throw new ApiFailureException(503, "registration_pending", "Candidate profile creation is still pending. Please retry later.");
        return await store.LockedAsync("user:" + user.Id, async () =>
        {
            await store.ReloadAsync(user, ct);
            if (!user.IsActive || !user.RegistrationCompleted) throw InputValidation.InvalidCredentials();
            var token = NewToken(user.Id, Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(7));
            store.AddRefresh(token.Entity);
            store.Audit(user.Id, "login", true);
            return new SessionResult(issuer.Issue(user, await ResponseAsync(user, ct), token.Entity.SessionId), token.Raw, token.Entity.ExpiresUtc);
        }, ct);
    }

    public async Task<SessionResult> RefreshAsync(string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 256) throw InputValidation.InvalidCredentials();
        var hash = TokenIssuer.Hash(token);
        var userId = await store.RefreshUserIdAsync(hash, ct) ?? throw InputValidation.InvalidCredentials();
        var result = await store.LockedAsync<SessionResult?>("user:" + userId, async () =>
        {
            var old = await store.RefreshAsync(hash, ct);
            var user = await store.UserAsync(userId, ct);
            if (user is null || old is null) return null;
            if (old.RevokedUtc.HasValue)
            {
                await store.RevokeSessionAsync(old.SessionId, ct);
                store.Audit(userId, "refresh_reuse", false);
                return null; // Commit family revocation before returning 401.
            }
            if (old.ExpiresUtc <= DateTimeOffset.UtcNow || !user.IsActive || !user.RegistrationCompleted || await users.IsLockedOutAsync(user))
            { await store.RevokeSessionAsync(old.SessionId, ct); return null; }
            var next = NewToken(user.Id, old.SessionId, old.ExpiresUtc);
            old.RevokedUtc = DateTimeOffset.UtcNow; old.ReplacedById = next.Entity.Id;
            store.AddRefresh(next.Entity); store.Audit(userId, "refresh", true);
            return new SessionResult(issuer.Issue(user, await ResponseAsync(user, ct), old.SessionId), next.Raw, next.Entity.ExpiresUtc);
        }, ct);
        return result ?? throw InputValidation.InvalidCredentials();
    }

    public async Task LogoutAsync(string? token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 256) return;
        var hash = TokenIssuer.Hash(token);
        var id = await store.RefreshUserIdAsync(hash, ct);
        if (id is null) return;
        await store.LockedAsync("user:" + id, async () =>
        {
            var stored = await store.RefreshAsync(hash, ct);
            if (stored is not null) await store.RevokeSessionAsync(stored.SessionId, ct);
            store.Audit(id, "logout", true); return true;
        }, ct);
    }

    public async Task<UserResponse> MeAsync(CancellationToken ct) => await ResponseAsync(
        await store.UserAsync(actor.SubjectId, ct) ?? throw InputValidation.InvalidCredentials(), ct);

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct)
    {
        InputValidation.Check(request);
        var id = actor.SubjectId;
        await store.LockedAsync("user:" + id, async () =>
        {
            var user = await store.UserAsync(id, ct) ?? throw InputValidation.InvalidCredentials();
            InputValidation.IdentityResult(await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword));
            user.AuthVersion++; await store.RevokeUserAsync(id, ct); store.Audit(id, "password_changed", true); return true;
        }, ct);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct)
    {
        InputValidation.Check(request);
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive || !user.RegistrationCompleted) return;
        var token = await users.GeneratePasswordResetTokenAsync(user);
        try { await delivery.DeliverAsync(user.Email!, token, ct); }
        catch (Exception exception) when (exception is not OperationCanceledException)
        { logger.LogWarning("Password reset delivery failed ({FailureType}); no delivery is claimed.", exception.GetType().Name); }
        store.Audit(user.Id, "password_reset_requested", true); await store.SaveAsync(ct);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        InputValidation.Check(request);
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null) throw new ApiFailureException(400, "invalid_reset", "The reset request is invalid or expired.");
        await store.LockedAsync("user:" + user.Id, async () =>
        {
            await store.ReloadAsync(user, ct);
            if (!user.IsActive || !user.RegistrationCompleted) throw new ApiFailureException(400, "invalid_reset", "The reset request is invalid or expired.");
            var result = await users.ResetPasswordAsync(user, request.Token, request.NewPassword);
            if (!result.Succeeded) throw new ApiFailureException(400, "invalid_reset", "The reset request or new password is invalid.");
            user.AuthVersion++; await store.RevokeUserAsync(user.Id, ct);
            store.Audit(user.Id, "password_reset", true); return true;
        }, ct);
    }

    internal async Task<UserResponse> ResponseAsync(ApplicationUser user, CancellationToken ct)
    {
        var profile = await store.ProfileAsync(user.Id, ct);
        return new(user.Id, user.Email!, profile?.FirstName ?? "", profile?.LastName ?? "", user.PhoneNumber,
            user.IsActive, user.RegistrationCompleted, (await users.GetRolesAsync(user)).ToArray());
    }
    private static (RefreshToken Entity, string Raw) NewToken(string user, Guid session, DateTimeOffset expires)
    {
        var raw = TokenIssuer.NewRefresh();
        return (new RefreshToken { UserId = user, SessionId = session, TokenHash = TokenIssuer.Hash(raw), ExpiresUtc = expires }, raw);
    }
}
