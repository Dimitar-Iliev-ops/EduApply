namespace EduApply.Admission.BLL.Scoring;
public sealed record ClassScorePreviewResponse(int ClassId,string ClassName,int Position,ScoreCalculationResult Calculation);
