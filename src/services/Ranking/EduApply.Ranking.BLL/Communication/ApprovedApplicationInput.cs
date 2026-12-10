using System.ComponentModel.DataAnnotations;
namespace EduApply.Ranking.BLL.Communication;
public sealed record ApprovedApplicationInput(int ApplicationId, string IdentitySubjectId, long RegistrationNumber, IReadOnlyDictionary<string, decimal> Components, IReadOnlyList<PreferenceInput> Preferences);
