using EduApply.Identity.BLL.Authentication;
namespace EduApply.Identity.BLL.Administration;
public interface IUserAdministrationService
{
    Task<UserPageResponse> ListAsync(int page, int pageSize, string? search, bool? active, CancellationToken ct, string? role = null);
    Task<UserResponse> GetAsync(string id, CancellationToken ct);
    Task<UserResponse> CreateCommissionAsync(CreateCommissionRequest request, CancellationToken ct);
    Task SetStatusAsync(string id, SetUserStatusRequest request, CancellationToken ct);
    Task SetRoleAsync(string id, SetUserRoleRequest request, CancellationToken ct);
}
