using EduApply.Admission.DAL.Configuration;
namespace EduApply.Admission.BLL.Scoring;
public static class ScoreFormulaMapper
{
    public static ScoreFormulaDefinition Definition(ScoreFormula f,bool persisted=true)=>new()
    {
        FormulaId=persisted?f.Id:null,DefinitionId=persisted?f.DefinitionId:null,Version=f.Version,Name=f.Name,StrategyKey=f.StrategyKey,StrategyVersion=f.StrategyVersion,PolicyVersion=f.PolicyVersion,
        MaximumScore=f.MaximumScore,DecimalPlaces=f.DecimalPlaces,RoundingMode=f.RoundingMode,EntranceSubjectId=f.EntranceSubjectId,MinimumEntranceScore=f.MinimumEntranceScore,
        Components=f.Components.OrderBy(x=>x.Sequence).Select(c=>new ScoreFormulaComponentDefinition(c.SubjectId,c.Subject.Code,c.Subject.Name,c.Subject.ResultType.ToString(),c.Subject.MinimumScore,c.Subject.MaximumScore,c.Sequence,c.Coefficient,c.IsRequired)).ToArray()
    };
}
