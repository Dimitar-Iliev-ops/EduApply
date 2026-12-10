namespace EduApply.Ranking.BLL.Scoring;
public interface IScoreCalculationStrategy
{
    string Key {get;}
    string Version {get;}
    string Name {get;}
    string Description {get;}
    IReadOnlyList<ScoreIssue> ValidateConfiguration(ScoreFormulaDefinition formula);
    decimal MaximumUnroundedScore(ScoreFormulaDefinition formula);
    string Describe(ScoreFormulaDefinition formula);
    ScoreStrategyEvaluation Calculate(ValidatedScoreFormula formula,CandidateScoreContext context);
}
