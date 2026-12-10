using System.ComponentModel.DataAnnotations;
namespace EduApply.Identity.BLL.Authentication;
public sealed class ChangePasswordRequest
{
    [Required, StringLength(128)] public string CurrentPassword { get; init; } = "";
    [Required, StringLength(128, MinimumLength = 12)] public string NewPassword { get; init; } = "";
    [Required, Compare(nameof(NewPassword))] public string ConfirmPassword { get; init; } = "";
}
