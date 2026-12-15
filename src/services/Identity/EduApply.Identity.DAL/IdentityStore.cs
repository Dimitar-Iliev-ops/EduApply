using System.Data;
using Microsoft.EntityFrameworkCore;
namespace EduApply.Identity.DAL;

public sealed class IdentityStore(IdentityDbContext db)
{
    public async Task<T> LockedAsync<T>(string resource, Func<Task<T>> action, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await AcquireLockAsync(resource, ct);
        var value = await action();
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return value;
    }
    public async Task AcquireLockAsync(string resource, CancellationToken ct)
    {
        var result = new Microsoft.Data.SqlClient.SqlParameter("@result", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var name = new Microsoft.Data.SqlClient.SqlParameter("@resource", "EduApply.Identity." + resource);
        await db.Database.ExecuteSqlRawAsync("EXEC @result = sys.sp_getapplock @Resource=@resource, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;", [result, name], ct);
        if ((int)result.Value < 0) throw new InvalidOperationException("Identity operation lock unavailable.");
    }
    public Task<string?> RefreshUserIdAsync(string hash, CancellationToken ct) => db.RefreshTokens.AsNoTracking()
        .Where(x => x.TokenHash == hash).Select(x => x.UserId).SingleOrDefaultAsync(ct);
    public async Task MigrateLegacyRolesAsync(CancellationToken ct)
    {
        foreach (var (oldName, newName) in new[] { ("Applicant", "Candidate"), ("Committee", "CommissionMember") })
        {
            var old = await db.Roles.SingleOrDefaultAsync(x => x.NormalizedName == oldName.ToUpperInvariant(), ct);
            if (old is null) continue;
            var canonical = await db.Roles.SingleOrDefaultAsync(x => x.NormalizedName == newName.ToUpperInvariant(), ct);
            if (canonical is null) { old.Name = newName; old.NormalizedName = newName.ToUpperInvariant(); }
            else
            {
                foreach (var membership in await db.UserRoles.Where(x => x.RoleId == old.Id).ToListAsync(ct))
                {
                    if (!await db.UserRoles.AnyAsync(x => x.UserId == membership.UserId && x.RoleId == canonical.Id, ct))
                        db.UserRoles.Add(new UserRole { UserId = membership.UserId, RoleId = canonical.Id });
                    db.UserRoles.Remove(membership);
                }
                foreach (var claim in await db.RoleClaims.Where(x => x.RoleId == old.Id).ToListAsync(ct)) claim.RoleId = canonical.Id;
                db.Roles.Remove(old);
            }
            await db.SaveChangesAsync(ct);
        }
        if (await db.Roles.AnyAsync(x => x.Name != "Candidate" && x.Name != "CommissionMember" && x.Name != "Administrator", ct))
            throw new InvalidOperationException("An unmapped legacy role needs an explicit migration decision.");
    }
    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
    public void AddProfile(UserProfile profile) => db.UserProfiles.Add(profile);
    public Task<UserProfile?> ProfileAsync(string userId, CancellationToken ct) => db.UserProfiles.SingleOrDefaultAsync(x => x.UserId == userId, ct);
    public Task<ApplicationUser?> UserAsync(string userId, CancellationToken ct) => db.Users.SingleOrDefaultAsync(x => x.Id == userId, ct);
    public Task ReloadAsync(ApplicationUser user, CancellationToken ct) => db.Entry(user).ReloadAsync(ct);
    public void AddRefresh(RefreshToken token) => db.RefreshTokens.Add(token);
    public Task<RefreshToken?> RefreshAsync(string hash, CancellationToken ct) => db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == hash, ct);
    public Task RevokeSessionAsync(Guid session, CancellationToken ct) => db.RefreshTokens.Where(x => x.SessionId == session && x.RevokedUtc == null)
        .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedUtc, DateTimeOffset.UtcNow), ct);
    public Task RevokeUserAsync(string user, CancellationToken ct) => db.RefreshTokens.Where(x => x.UserId == user && x.RevokedUtc == null)
        .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedUtc, DateTimeOffset.UtcNow), ct);
    public Task<bool> IsSessionActiveAsync(string user, int version, Guid session, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        return db.Users.AnyAsync(x => x.Id == user && x.IsActive && x.RegistrationCompleted && x.AuthVersion == version
            && db.RefreshTokens.Any(t => t.UserId == user && t.SessionId == session && t.RevokedUtc == null && t.ExpiresUtc > now), ct);
    }
    public void Audit(string? user, string action, bool success) => db.AuthenticationAuditLogs.Add(new() { UserId = user, Event = action, Success = success });
    public Task<List<string>> PendingUsersAsync(CancellationToken ct) => db.UserProfiles.Where(p => p.ProvisionedUtc == null
        && (p.LastProvisionAttemptUtc == null || p.LastProvisionAttemptUtc < DateTimeOffset.UtcNow.AddSeconds(-30)))
        .OrderBy(p => p.CreatedUtc).Select(p => p.UserId).Take(20).ToListAsync(ct);
    public Task<int> ActiveAdministratorCountAsync(CancellationToken ct) =>
        (from user in db.Users join membership in db.UserRoles on user.Id equals membership.UserId
         join role in db.Roles on membership.RoleId equals role.Id
         where role.Name == "Administrator" && user.IsActive && user.RegistrationCompleted select user.Id).CountAsync(ct);
    public async Task<(List<ApplicationUser> Users, long Total)> ListAsync(int page, int size, string? search, bool? active, CancellationToken ct, string? normalizedRole = null)
    {
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Email!.Contains(search));
        if (active.HasValue) query = query.Where(x => x.IsActive == active);
        if (normalizedRole is not null)
            query = query.Where(user => db.UserRoles.Any(link => link.UserId == user.Id &&
                db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == normalizedRole)));
        var count = await query.LongCountAsync(ct);
        var offset = ((long)page - 1) * size;
        return (offset > int.MaxValue ? [] : await query.OrderBy(x => x.Id).Skip((int)offset).Take(size).ToListAsync(ct), count);
    }
}
