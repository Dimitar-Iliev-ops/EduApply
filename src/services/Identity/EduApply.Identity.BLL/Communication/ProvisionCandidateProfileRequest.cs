using System.ComponentModel.DataAnnotations;
namespace EduApply.Identity.BLL.Communication;
public sealed record ProvisionCandidateProfileRequest([property: Required, StringLength(150, MinimumLength = 1)] string FullName);
