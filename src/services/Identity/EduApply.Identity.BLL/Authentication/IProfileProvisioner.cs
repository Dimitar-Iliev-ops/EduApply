namespace EduApply.Identity.BLL.Authentication;
public interface IProfileProvisioner
{
    Task<bool> ProvisionAsync(string userId, CancellationToken ct);
    Task RecoverAsync(CancellationToken ct);
}
