namespace EduApply.Ranking.BLL.Scoring;
public sealed class SpecializedProgramScoreStrategy : IScoreCalculationStrategy
{
    public string Key=>"SpecializedProgram";
    public string Version=>"1";
    public string Name=>"Scaled qualifying entrance examination";
    public string Description=>"A mandatory qualifying entrance exam is scaled to 0..100 before weighting; other exam results stay raw.";
    public IReadOnlyList<ScoreIssue> ValidateConfiguration(ScoreFormulaDefinition f)
    {
        var errors=new List<ScoreIssue>();var entrance=f.Components.FirstOrDefault(c=>c.SubjectId==f.EntranceSubjectId);
        if(f.Components.Any(c=>c.ResultType!="ExamScore")) errors.Add(new("specialized_exam_components_only","formula.components","SpecializedProgram accepts exam components only."));
        if(entrance is null||!entrance.IsRequired||!f.MinimumEntranceScore.HasValue||f.MinimumEntranceScore<entrance.MinimumScore||f.MinimumEntranceScore>entrance.MaximumScore||decimal.Round(f.MinimumEntranceScore??0,4)!=f.MinimumEntranceScore)
            errors.Add(new("invalid_entrance_configuration","formula.entranceSubjectId","Select a mandatory configured entrance exam and a threshold on its raw scale."));
        return errors;
    }
    public decimal MaximumUnroundedScore(ScoreFormulaDefinition f)=>f.Components.Sum(c=>(c.SubjectId==f.EntranceSubjectId?100:c.MaximumScore)*c.Coefficient);
    public string Describe(ScoreFormulaDefinition f)=>string.Join(" + ",f.Components.OrderBy(x=>x.Sequence).Select(c=>ScoringMath.Term(c,c.SubjectId==f.EntranceSubjectId?"(100 × "+ScoringMath.FractionText(c)+")":c.SubjectCode)))+"; entrance >= "+ScoreRoundingPolicy.Number(f.MinimumEntranceScore!.Value);
    public ScoreStrategyEvaluation Calculate(ValidatedScoreFormula formula,CandidateScoreContext context)
    {
        var f=formula.Definition;var components=ScoringMath.Components(f,context,(c,v)=>c.SubjectId==f.EntranceSubjectId?100*ScoringMath.Fraction(v,c):v,c=>c.SubjectId==f.EntranceSubjectId?"EntrancePoints100":"RawExam");
        var value=context.Results.Single(x=>x.SubjectId==f.EntranceSubjectId).Score;
        IReadOnlyList<ScoreIssue> issues=value<f.MinimumEntranceScore?[new("entrance_minimum_not_met","results","The configured entrance minimum was not met.",f.EntranceSubjectId,"Eligibility")]:[];
        return new(components.Sum(c=>c.Contribution??0),components,issues);
    }
}
