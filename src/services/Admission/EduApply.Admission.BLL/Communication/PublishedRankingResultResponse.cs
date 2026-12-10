using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Communication;
public sealed record PublishedRankingResultResponse(Guid ResultId, string IdentitySubjectId, int StageId, int? ClassId, decimal? Score, DateTimeOffset PublishedUtc);
