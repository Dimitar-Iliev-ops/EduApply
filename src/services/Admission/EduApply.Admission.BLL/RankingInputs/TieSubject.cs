using EduApply.Admission.BLL.Scoring;
namespace EduApply.Admission.BLL.RankingInputs;
public sealed record TieSubject(int SubjectId, string Code, string ResultType, decimal MinimumScore, decimal MaximumScore);
