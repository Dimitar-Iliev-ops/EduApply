using EduApply.Ranking.BLL.Scoring;
namespace EduApply.Ranking.BLL.RankingInputs;
public sealed record RankingCandidateInput(int ApplicationId, string IdentitySubjectId, long RegistrationNumber,
 long ApplicationRevision, int SubmissionRevision, string Status, DateTimeOffset ApprovedUtc,
 IReadOnlyList<ScoreInput> Results, IReadOnlyList<RankingPreferenceInput> Preferences);
