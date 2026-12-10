using System.ComponentModel.DataAnnotations;
namespace EduApply.Identity.BLL.Administration;
public sealed class SetUserRoleRequest
{
    [Required] public string Role { get; init; } = "";
}
