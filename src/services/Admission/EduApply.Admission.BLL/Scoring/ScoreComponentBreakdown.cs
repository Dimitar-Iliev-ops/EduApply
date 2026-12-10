namespace EduApply.Admission.BLL.Scoring;
public sealed record ScoreComponentBreakdown(int SubjectId,string SubjectCode,string ResultType,decimal? InputScore,decimal? TransformedValue,decimal Coefficient,decimal? Contribution,bool IsRequired,string State,string Transformation);
