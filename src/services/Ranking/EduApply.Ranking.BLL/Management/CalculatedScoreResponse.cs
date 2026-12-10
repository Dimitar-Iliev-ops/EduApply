using EduApply.Ranking.BLL.Scoring;
using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Ranking.BLL.Management;
public sealed record CalculatedScoreResponse(int ClassId,int PreferencePosition,decimal Score,bool IsEligible,
 decimal? Mathematics,decimal? Bulgarian,decimal? Grade,ScoreCalculationResult Calculation);
