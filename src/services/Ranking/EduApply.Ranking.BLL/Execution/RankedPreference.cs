using EduApply.Ranking.BLL.Scoring;
namespace EduApply.Ranking.BLL.Execution;
public sealed record RankedPreference(int ApplicationId, long RegistrationNumber, int ClassId, int Position,
 decimal Score, decimal? Mathematics, decimal? Bulgarian, decimal? Grade, ScoreCalculationResult Calculation);
