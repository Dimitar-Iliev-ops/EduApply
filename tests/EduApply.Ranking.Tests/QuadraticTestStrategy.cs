using EduApply.Ranking.BLL.Scoring;
namespace EduApply.Ranking.Tests;
// Test-only extension demonstrates that the resolver/calculator do not need another conditional branch.
public sealed class QuadraticTestStrategy : IScoreCalculationStrategy
{
    public string Key=>"TestQuadratic";
    public string Version=>"1";
    public string Name=>"Test extension";
    public string Description=>"Test-only quadratic points.";
    public IReadOnlyList<ScoreIssue> ValidateConfiguration(ScoreFormulaDefinition formula)=>[];
    public decimal MaximumUnroundedScore(ScoreFormulaDefinition formula)=>formula.Components.Sum(x=>x.MaximumScore*x.Coefficient);
    public string Describe(ScoreFormulaDefinition formula)=>"Quadratic test score";
    public ScoreStrategyEvaluation Calculate(ValidatedScoreFormula formula,CandidateScoreContext context)
    {var c=ScoringMath.Components(formula.Definition,context,(x,v)=>v*v/x.MaximumScore,_=>"Quadratic");return new(c.Sum(x=>x.Contribution??0),c,[]);}
}
