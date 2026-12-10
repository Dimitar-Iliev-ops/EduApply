namespace EduApply.Admission.BLL.Candidates;
public sealed record PreferenceResponse(int ClassId, string ClassCode, string ClassName, int Position, int ScoreFormulaId, int FormulaVersion);
