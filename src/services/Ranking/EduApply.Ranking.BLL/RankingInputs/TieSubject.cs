using EduApply.Ranking.BLL.Scoring;
namespace EduApply.Ranking.BLL.RankingInputs;
public sealed record TieSubject(int SubjectId, string Code, string ResultType, decimal MinimumScore, decimal MaximumScore);
