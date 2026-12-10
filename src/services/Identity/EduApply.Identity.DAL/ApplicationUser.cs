using Microsoft.AspNetCore.Identity;
namespace EduApply.Identity.DAL;
public sealed class ApplicationUser : IdentityUser
{
    public bool IsActive { get; set; } = true;
    public bool RegistrationCompleted { get; set; }
    public int AuthVersion { get; set; } = 1;
}
