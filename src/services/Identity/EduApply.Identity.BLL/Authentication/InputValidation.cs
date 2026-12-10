using System.ComponentModel.DataAnnotations;
using EduApply.ServiceDefaults.Security;
using Microsoft.AspNetCore.Identity;
namespace EduApply.Identity.BLL.Authentication;
internal static class InputValidation
{
    public static void Check(object value)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(value, new ValidationContext(value), errors, true))
            throw new ApiFailureException(400, "validation_failed", string.Join(" ", errors.Select(x => x.ErrorMessage)));
    }
    public static void IdentityResult(IdentityResult result)
    {
        if (!result.Succeeded) throw new ApiFailureException(400, "identity_validation_failed",
            string.Join(" ", result.Errors.Select(x => x.Description)));
    }
    public static ApiFailureException InvalidCredentials() => new(401, "invalid_credentials", "The credentials or session are invalid.");
}
