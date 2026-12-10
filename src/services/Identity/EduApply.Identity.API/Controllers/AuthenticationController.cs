using EduApply.Identity.API.Contracts;
using EduApply.Identity.API.Security;
using EduApply.Identity.BLL.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace EduApply.Identity.API.Controllers;
[ApiController]
[Route("api/auth")]
[Route("api/v1/identity")]
[EnableRateLimiting("authentication")]
[ServiceFilter<CsrfValidationFilter>]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthenticationController(IAuthenticationService service, IAntiforgery antiforgery) : ControllerBase
{
    [HttpGet("csrf")]
    public ActionResult<CsrfResponse> Csrf() => new CsrfResponse(antiforgery.GetAndStoreTokens(HttpContext).RequestToken!);
    [HttpPost("register")]
    public async Task<ActionResult<RegistrationResponse>> Register(RegisterRequest request, CancellationToken ct) =>
        StatusCode(201, await service.RegisterAsync(request, ct));
    [HttpPost("login")]
    public async Task<ActionResult<AccessTokenResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var session = await service.LoginAsync(request, ct);
        RefreshCookie.Set(Response, session.RefreshToken, session.RefreshExpiresUtc);
        return session.Response;
    }
    [HttpPost("refresh")]
    public async Task<ActionResult<AccessTokenResponse>> Refresh(CancellationToken ct)
    {
        try
        {
            var session = await service.RefreshAsync(Request.Cookies[RefreshCookie.Name] ?? "", ct);
            RefreshCookie.Set(Response, session.RefreshToken, session.RefreshExpiresUtc);
            return session.Response;
        }
        catch { RefreshCookie.Delete(Response); throw; }
    }
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await service.LogoutAsync(Request.Cookies[RefreshCookie.Name], ct);
        RefreshCookie.Delete(Response); return NoContent();
    }
    [Authorize, HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me(CancellationToken ct) => await service.MeAsync(ct);
    [Authorize, HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    { await service.ChangePasswordAsync(request, ct); RefreshCookie.Delete(Response); return NoContent(); }
    [HttpPost("forgot-password"), EnableRateLimiting("password-reset")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        await service.ForgotPasswordAsync(request, ct);
        return Accepted(new PasswordResetRequestResponse("If the account is eligible and password reset delivery is configured, reset instructions will be sent. Development outbox messages are not delivered emails."));
    }
    [HttpPost("reset-password"), EnableRateLimiting("password-reset")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    { await service.ResetPasswordAsync(request, ct); RefreshCookie.Delete(Response); return NoContent(); }
}
