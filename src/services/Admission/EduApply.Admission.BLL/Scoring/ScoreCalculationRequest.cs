namespace EduApply.Admission.BLL.Scoring;
public sealed record ScoreCalculationRequest(ScoreFormulaDefinition Formula,CandidateScoreContext Context);
