using EduApply.Ranking.BLL.Scoring;
using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Ranking.BLL.Management;
public sealed record RankingResultResponse(int ApplicationId,long RegistrationNumber,int? ClassId,string? ClassName,int? PreferencePosition,string Reason,IReadOnlyList<CalculatedScoreResponse> Scores);
