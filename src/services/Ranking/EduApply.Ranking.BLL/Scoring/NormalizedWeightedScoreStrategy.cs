namespace EduApply.Ranking.BLL.Scoring;
public sealed class NormalizedWeightedScoreStrategy : IScoreCalculationStrategy
{
    public string Key=>"NormalizedWeightedExams";
    public string Version=>"1";
    public string Name=>"Weighted normalized average";
    public string Description=>"Normalize each configured scale to 0..1, average by fixed configured weights, then scale to MaximumScore.";
    public IReadOnlyList<ScoreIssue> ValidateConfiguration(ScoreFormulaDefinition f)=>ScoringMath.NoEntranceFields(f);
    public decimal MaximumUnroundedScore(ScoreFormulaDefinition f)=>f.MaximumScore;
    public string Describe(ScoreFormulaDefinition f)=>ScoreRoundingPolicy.Number(f.MaximumScore)+" × ("+string.Join(" + ",f.Components.OrderBy(x=>x.Sequence).Select(c=>ScoringMath.Term(c,ScoringMath.FractionText(c))))+") / "+ScoreRoundingPolicy.Number(f.Components.Sum(c=>c.Coefficient));
    public ScoreStrategyEvaluation Calculate(ValidatedScoreFormula formula,CandidateScoreContext context)
    {
        var f=formula.Definition;var sum=f.Components.Sum(c=>c.Coefficient);
        var components=ScoringMath.Components(f,context,(c,v)=>ScoringMath.Fraction(v,c),_=>"NormalizedRange");
        return new(components.Sum(c=>c.Contribution??0)/sum*f.MaximumScore,components,[]);
    }
}
