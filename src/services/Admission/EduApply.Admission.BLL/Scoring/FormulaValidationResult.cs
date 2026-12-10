namespace EduApply.Admission.BLL.Scoring;
public sealed record FormulaValidationResult(bool IsValid,decimal? TheoreticalMaximum,decimal? ExpectedMaximumScore,string HumanReadableFormula,IReadOnlyList<ScoreIssue> Issues);
