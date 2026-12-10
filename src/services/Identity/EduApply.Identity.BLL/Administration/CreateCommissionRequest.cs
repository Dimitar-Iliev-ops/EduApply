using System.ComponentModel.DataAnnotations;
namespace EduApply.Identity.BLL.Administration;
public sealed class CreateCommissionRequest
{
    [Required, StringLength(70, MinimumLength = 1)] public string FirstName { get; init; } = "";
    [Required, StringLength(70, MinimumLength = 1)] public string LastName { get; init; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; init; } = "";
    [Required, StringLength(128, MinimumLength = 12)] public string Password { get; init; } = "";
}
