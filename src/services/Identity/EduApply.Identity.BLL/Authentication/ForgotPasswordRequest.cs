using System.ComponentModel.DataAnnotations;
namespace EduApply.Identity.BLL.Authentication;
public sealed class ForgotPasswordRequest
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; init; } = "";
}
