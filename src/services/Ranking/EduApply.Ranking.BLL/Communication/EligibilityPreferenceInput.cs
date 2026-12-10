namespace EduApply.Ranking.BLL.Communication;
public sealed record EligibilityPreferenceInput(int ClassId,string ClassCode,string ClassName,int Position,int ScoreFormulaId,int FormulaVersion);
