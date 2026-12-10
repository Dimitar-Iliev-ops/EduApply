namespace EduApply.Identity.BLL.Authentication;
public interface IAuthenticationService
{
    Task<RegistrationResponse> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<SessionResult> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<SessionResult> RefreshAsync(string token, CancellationToken ct);
    Task LogoutAsync(string? token, CancellationToken ct);
    Task<UserResponse> MeAsync(CancellationToken ct);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct);
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct);
}
