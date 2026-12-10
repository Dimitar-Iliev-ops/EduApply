namespace EduApply.Identity.BLL.Authentication;
public sealed record IdentityLookupResponse(string SubjectId, bool IsActive, IReadOnlyList<string> Roles, string FirstName = "", string LastName = "", string Email = "", string? PhoneNumber = null);
