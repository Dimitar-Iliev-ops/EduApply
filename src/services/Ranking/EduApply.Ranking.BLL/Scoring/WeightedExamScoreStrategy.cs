namespace EduApply.Ranking.BLL.Scoring;
public sealed class WeightedExamScoreStrategy : IScoreCalculationStrategy
{
    public string Key=>"WeightedExams";
    public string Version=>"1";
    public string Name=>"Raw weighted academic scores";
    public string Description=>"Sum coefficient × raw score. Exam and grade scales remain raw for compatibility with the reserved key.";
    public IReadOnlyList<ScoreIssue> ValidateConfiguration(ScoreFormulaDefinition f)=>ScoringMath.NoEntranceFields(f);
    public decimal MaximumUnroundedScore(ScoreFormulaDefinition f)=>f.Components.Sum(c=>c.MaximumScore*c.Coefficient);
    public string Describe(ScoreFormulaDefinition f)=>string.Join(" + ",f.Components.OrderBy(x=>x.Sequence).Select(c=>ScoringMath.Term(c,c.SubjectCode)));
    public ScoreStrategyEvaluation Calculate(ValidatedScoreFormula formula,CandidateScoreContext context)
    {var components=ScoringMath.Components(formula.Definition,context,(_,v)=>v,_=>"Raw");return new(components.Sum(c=>c.Contribution??0),components,[]);}
}
