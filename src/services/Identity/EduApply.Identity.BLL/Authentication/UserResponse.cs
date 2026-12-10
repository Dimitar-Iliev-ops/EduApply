namespace EduApply.Identity.BLL.Authentication;
public sealed record UserResponse(string Id, string Email, string FirstName, string LastName,
    string? PhoneNumber, bool IsActive, bool RegistrationCompleted, IReadOnlyList<string> Roles);
