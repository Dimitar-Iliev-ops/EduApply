namespace EduApply.Admission.BLL.Scoring;
public sealed record ScoreEligibilityDefinition(int SubjectId,string SubjectCode,decimal MinimumScore,decimal MaximumScore,decimal MinimumRequiredScore);
