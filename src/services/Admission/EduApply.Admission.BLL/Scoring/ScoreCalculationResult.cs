namespace EduApply.Admission.BLL.Scoring;
public sealed record ScoreCalculationResult(int? ApplicationId,long? ApplicationRevision,int? SubmissionRevision,int? ClassId,int? FormulaId,Guid? DefinitionId,int FormulaVersion,string StrategyKey,string StrategyVersion,string PolicyVersion,int DecimalPlaces,string RoundingMode,string HumanReadableFormula,bool IsValid,bool IsEligible,decimal? UnroundedTotal,decimal? TotalScore,decimal MaximumScore,IReadOnlyList<ScoreComponentBreakdown> Components,IReadOnlyList<ScoreIssue> Issues)
{
    public string EligibilityScope=>"AcademicInputsOnly";
}
