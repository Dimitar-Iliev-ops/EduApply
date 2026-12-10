using System.ComponentModel.DataAnnotations;
namespace EduApply.Identity.BLL.Authentication;
public sealed class ResetPasswordRequest
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; init; } = "";
    [Required, StringLength(4096)] public string Token { get; init; } = "";
    [Required, StringLength(128, MinimumLength = 12)] public string NewPassword { get; init; } = "";
    [Required, Compare(nameof(NewPassword))] public string ConfirmPassword { get; init; } = "";
}
