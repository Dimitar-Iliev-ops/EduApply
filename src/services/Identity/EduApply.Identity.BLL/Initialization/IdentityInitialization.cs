using EduApply.Identity.BLL.Authentication;
using EduApply.Identity.DAL;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
namespace EduApply.Identity.BLL.Initialization;
public sealed class IdentityInitialization(RoleManager<ApplicationRole> roles, UserManager<ApplicationUser> users,
    IdentityStore store, IConfiguration configuration, IHostEnvironment environment)
{
    public async Task InitializeAsync(CancellationToken ct)
    {
        await store.LockedAsync("privileged-administration", async () =>
        {
            await store.MigrateLegacyRolesAsync(ct);
            foreach (var name in new[] { "Candidate", "CommissionMember", "Administrator" })
                if (!await roles.RoleExistsAsync(name)) InputValidation.IdentityResult(await roles.CreateAsync(new ApplicationRole { Name = name }));
            if (environment.IsDevelopment())
                foreach (var role in new[] { "Administrator", "CommissionMember" })
                {
                    var email = configuration[$"DevelopmentAccounts:{role}:Email"];
                    var password = configuration[$"DevelopmentAccounts:{role}:Password"];
                    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) continue;
                    var existing = await users.FindByEmailAsync(email);
                    if (existing is not null)
                    {
                        if (!await users.IsInRoleAsync(existing, role)) throw new InvalidOperationException("Development seed email belongs to another role; no privileges were changed.");
                        continue;
                    }
                    var user = new ApplicationUser { UserName = email, Email = email, RegistrationCompleted = true };
                    InputValidation.IdentityResult(await users.CreateAsync(user, password));
                    InputValidation.IdentityResult(await users.AddToRoleAsync(user, role));
                    store.AddProfile(new UserProfile { UserId = user.Id, FirstName = "Development", LastName = role, ProvisionedUtc = DateTimeOffset.UtcNow });
                    store.Audit(user.Id, "development_account_created", true);
                }
            return true;
        }, ct);
    }
}
