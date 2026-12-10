using System.ComponentModel.DataAnnotations;
namespace EduApply.Identity.BLL.Authentication;
public sealed class RegisterRequest
{
    [Required, StringLength(70, MinimumLength = 1)] public string FirstName { get; init; } = "";
    [Required, StringLength(70, MinimumLength = 1)] public string LastName { get; init; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; init; } = "";
    [Required, StringLength(128, MinimumLength = 12)] public string Password { get; init; } = "";
    [Required, Compare(nameof(Password))] public string ConfirmPassword { get; init; } = "";
    [Phone, StringLength(30)] public string? PhoneNumber { get; init; }
}
