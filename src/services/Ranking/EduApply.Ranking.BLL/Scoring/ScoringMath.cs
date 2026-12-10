namespace EduApply.Ranking.BLL.Scoring;
public static class ScoringMath
{
    public static decimal Fraction(decimal score,ScoreFormulaComponentDefinition c)=>(score-c.MinimumScore)/(c.MaximumScore-c.MinimumScore);
    public static IReadOnlyList<ScoreComponentBreakdown> Components(ScoreFormulaDefinition f,CandidateScoreContext ctx,Func<ScoreFormulaComponentDefinition,decimal,decimal> transform,Func<ScoreFormulaComponentDefinition,string> label)
    {
        var values=ctx.Results.ToDictionary(x=>x.SubjectId,x=>x.Score);
        return f.Components.OrderBy(x=>x.Sequence).Select(c=>{
            if(!values.TryGetValue(c.SubjectId,out var value)) return new ScoreComponentBreakdown(c.SubjectId,c.SubjectCode,c.ResultType,null,null,c.Coefficient,null,c.IsRequired,"OmittedOptional",label(c));
            var transformed=transform(c,value);
            return new ScoreComponentBreakdown(c.SubjectId,c.SubjectCode,c.ResultType,value,transformed,c.Coefficient,transformed*c.Coefficient,c.IsRequired,"Included",label(c));
        }).ToArray();
    }
    public static string Term(ScoreFormulaComponentDefinition c,string value)=>ScoreRoundingPolicy.Number(c.Coefficient)+" × "+value;
    public static string FractionText(ScoreFormulaComponentDefinition c)=>"(("+c.SubjectCode+" - "+ScoreRoundingPolicy.Number(c.MinimumScore)+") / "+ScoreRoundingPolicy.Number(c.MaximumScore-c.MinimumScore)+")";
    public static IReadOnlyList<ScoreIssue> NoEntranceFields(ScoreFormulaDefinition f)=>f.EntranceSubjectId.HasValue||f.MinimumEntranceScore.HasValue?[new("unsupported_entrance_configuration","formula","Entrance parameters are supported only by an entrance strategy.")]:[];
}
