namespace EduApply.Ranking.BLL.Scoring;
public sealed class ExamAndGradeScoreStrategy : IScoreCalculationStrategy
{
    public string Key=>"ExamAndGrade";
    public string Version=>"1";
    public string Name=>"Exam weights and normalized grade points";
    public string Description=>"Raw weighted exams plus each grade's 0..1 fraction multiplied by its configured maximum point contribution.";
    public IReadOnlyList<ScoreIssue> ValidateConfiguration(ScoreFormulaDefinition f)
    {
        var errors=ScoringMath.NoEntranceFields(f).ToList();
        if(!f.Components.Any(c=>c.ResultType=="ExamScore")||!f.Components.Any(c=>c.ResultType=="Grade")) errors.Add(new("mixed_components_required","formula.components","ExamAndGrade requires exam and grade components."));
        return errors;
    }
    public decimal MaximumUnroundedScore(ScoreFormulaDefinition f)=>f.Components.Sum(c=>c.ResultType=="Grade"?c.Coefficient:c.MaximumScore*c.Coefficient);
    public string Describe(ScoreFormulaDefinition f)=>string.Join(" + ",f.Components.OrderBy(x=>x.Sequence).Select(c=>ScoringMath.Term(c,c.ResultType=="Grade"?ScoringMath.FractionText(c):c.SubjectCode)));
    public ScoreStrategyEvaluation Calculate(ValidatedScoreFormula formula,CandidateScoreContext context)
    {var components=ScoringMath.Components(formula.Definition,context,(c,v)=>c.ResultType=="Grade"?ScoringMath.Fraction(v,c):v,c=>c.ResultType=="Grade"?"GradeFraction":"RawExam");return new(components.Sum(c=>c.Contribution??0),components,[]);}
}
