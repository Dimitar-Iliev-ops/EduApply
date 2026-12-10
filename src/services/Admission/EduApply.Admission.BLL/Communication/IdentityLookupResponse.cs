using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Communication;
public sealed record IdentityLookupResponse(string SubjectId, bool IsActive, IReadOnlyList<string> Roles, string FirstName = "", string LastName = "", string Email = "", string? PhoneNumber = null);
