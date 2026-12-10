using EduApply.Ranking.BLL.Scoring;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Ranking.Tests;
public sealed class ScoreCalculationTests
{
    private static ServiceProvider Provider()=>new ServiceCollection().AddScoreCalculation().BuildServiceProvider();
    private static ScoreFormulaComponentDefinition Exam(int id,string code,int sequence,decimal coefficient=1,decimal max=100,bool required=true)=>new(id,code,code,"ExamScore",0,max,sequence,coefficient,required);
    private static ScoreFormulaDefinition Mixed(string strategy,decimal maximum)=>new() {Name="Project example",StrategyKey=strategy,MaximumScore=maximum,
        Components=[Exam(1,"MATH",1,2),Exam(2,"BG",2,2),new(3,"GRADE","Configured grade","Grade",2,6,3,40)]};
    private static CandidateScoreContext Context()=>new() {ApplicationId=7,ApplicationRevision=9,ClassId=4,Results=[new(1,80),new(2,90),new(3,5)]};
    [Theory]
    [InlineData("WeightedExams",640,540)]
    [InlineData("ExamAndGrade",440,370)]
    [InlineData("NormalizedWeightedExams",500,379.55)]
    public void GenuineStrategiesProduceDifferentExactScores(string strategy,decimal maximum,decimal expected)
    {
        using var services=Provider();var result=services.GetRequiredService<IScoreCalculationService>().Calculate(new(Mixed(strategy,maximum),Context()));
        Assert.True(result.IsValid);Assert.True(result.IsEligible);Assert.Equal(expected,result.TotalScore);Assert.Equal(3,result.Components.Count);
        Assert.Equal(40m,result.Components[2].Coefficient);Assert.Contains("MATH",result.HumanReadableFormula);Assert.Equal("FinalOnly-v1",result.PolicyVersion);
    }
    [Fact]
    public void TechnologyAndLanguageProgramsUseConfigurationRatherThanRecompiledFormulas()
    {
        using var services=Provider();var engine=services.GetRequiredService<IScoreCalculationService>();var technology=Mixed("ExamAndGrade",440);
        var language=technology with {Name="Language example",Components=[technology.Components[0] with {Coefficient=1},technology.Components[1] with {Coefficient=3},technology.Components[2]]};
        Assert.Equal(370m,engine.Calculate(new(technology,Context())).TotalScore);Assert.Equal(380m,engine.Calculate(new(language,Context())).TotalScore);
    }
    [Fact]
    public void SpecializedEntranceIsScaledAndQualifiesIndependentlyOfOrdinaryExamWeights()
    {
        using var services=Provider();var engine=services.GetRequiredService<IScoreCalculationService>();
        var formula=new ScoreFormulaDefinition {Name="Specialized example",StrategyKey="SpecializedProgram",MaximumScore=400,EntranceSubjectId=3,MinimumEntranceScore=12,
            Components=[Exam(3,"ENTRANCE",1,2,20),Exam(1,"MATH",2),Exam(2,"BG",3)]};
        var context=new CandidateScoreContext {Results=[new(3,16),new(1,80),new(2,90)]};
        var result=engine.Calculate(new(formula,context));Assert.Equal(330m,result.TotalScore);Assert.True(result.IsEligible);Assert.Equal(80m,result.Components[0].TransformedValue);
        var raw=engine.Calculate(new(formula with {StrategyKey="WeightedExams",MaximumScore=240,EntranceSubjectId=null,MinimumEntranceScore=null},context));Assert.Equal(202m,raw.TotalScore);
        var below=engine.Calculate(new(formula,context with {Results=[new(3,11),new(1,80),new(2,90)]}));Assert.True(below.IsValid);Assert.False(below.IsEligible);Assert.Equal(280m,below.TotalScore);Assert.Contains(below.Issues,x=>x.Code=="entrance_minimum_not_met");
    }
    [Theory]
    [InlineData("ToEven",3.005,3.00)] [InlineData("AwayFromZero",3.005,3.01)]
    [InlineData("ToEven",3.015,3.02)] [InlineData("AwayFromZero",3.015,3.02)]
    public void OnlyTheFinalTotalIsRounded(string mode,decimal input,decimal expected)
    {
        using var services=Provider();var formula=new ScoreFormulaDefinition {Name="Boundary",StrategyKey="WeightedExams",MaximumScore=100,RoundingMode=mode,Components=[Exam(1,"EXAM",1)]};
        var score=services.GetRequiredService<IScoreCalculationService>().Calculate(new(formula,new() {Results=[new(1,input)]}));Assert.Equal(input,score.UnroundedTotal);Assert.Equal(expected,score.TotalScore);
    }
    [Fact]
    public void IntermediateContributionsAreNeverRounded()
    {
        using var services=Provider();var f=new ScoreFormulaDefinition {Name="No intermediate rounding",StrategyKey="WeightedExams",MaximumScore=200,Components=[Exam(1,"ONE",1),Exam(2,"TWO",2)]};
        var result=services.GetRequiredService<IScoreCalculationService>().Calculate(new(f,new() {Results=[new(1,1.005m),new(2,1.005m)]}));
        Assert.Equal(2.01m,result.TotalScore);Assert.All(result.Components,c=>Assert.Equal(1.005m,c.Contribution));
    }
    [Fact]
    public void MissingRequiredAndOmittedOptionalInputsAreDifferentFromRealZero()
    {
        using var services=Provider();var engine=services.GetRequiredService<IScoreCalculationService>();
        var f=new ScoreFormulaDefinition {Name="Optional",StrategyKey="WeightedExams",MaximumScore=200,Components=[Exam(1,"REQUIRED",1),Exam(2,"OPTIONAL",2,required:false)]};
        var missing=engine.Calculate(new(f,new()));Assert.False(missing.IsValid);Assert.Null(missing.TotalScore);Assert.Contains(missing.Issues,x=>x.Code=="required_result_missing");
        var omitted=engine.Calculate(new(f,new() {Results=[new(1,0)]}));Assert.True(omitted.IsValid);Assert.Equal(0m,omitted.TotalScore);Assert.Equal(0m,omitted.Components[0].InputScore);Assert.Null(omitted.Components[1].InputScore);Assert.Null(omitted.Components[1].Contribution);Assert.Equal("OmittedOptional",omitted.Components[1].State);
        var normalized=engine.Calculate(new(f with {StrategyKey="NormalizedWeightedExams",MaximumScore=100},new() {Results=[new(1,100)]}));Assert.Equal(50m,normalized.TotalScore);
    }
    [Theory]
    [InlineData(0)] [InlineData(-1)] [InlineData(101)] [InlineData(0.12345)]
    public void InvalidCoefficientsProduceValidationInformation(decimal coefficient)
    {
        using var services=Provider();var f=new ScoreFormulaDefinition {Name="Bad",StrategyKey="WeightedExams",MaximumScore=100,Components=[Exam(1,"EXAM",1,coefficient)]};
        var result=services.GetRequiredService<IScoreCalculationService>().Calculate(new(f,new() {Results=[new(1,50)]}));Assert.False(result.IsValid);Assert.Null(result.TotalScore);Assert.Contains(result.Issues,x=>x.Code=="invalid_coefficient");
    }
    [Fact]
    public void MaximumIsTheCanonicalRoundedTheoreticalMaximum()
    {
        using var services=Provider();var engine=services.GetRequiredService<IScoreCalculationService>();var f=new ScoreFormulaDefinition {Name="Precise maximum",StrategyKey="WeightedExams",MaximumScore=0.02m,Components=[Exam(1,"SMALL",1,0.1234m,0.1234m)]};
        var valid=engine.Validate(f);Assert.True(valid.IsValid);Assert.Equal(0.01522756m,valid.TheoreticalMaximum);Assert.Equal(0.02m,valid.ExpectedMaximumScore);
        var invalid=engine.Validate(f with {MaximumScore=1});Assert.False(invalid.IsValid);Assert.Contains(invalid.Issues,x=>x.Code=="maximum_score_mismatch");
        Assert.False(engine.Validate(f with {StrategyKey="NormalizedWeightedExams",MaximumScore=100.1234m}).IsValid);
    }
    [Theory]
    [InlineData("Script","1","FinalOnly-v1")] [InlineData("WeightedExams","99","FinalOnly-v1")] [InlineData("WeightedExams","1","Future")]
    public void UnknownStrategyImplementationAndPolicyVersionsAreRejected(string key,string version,string policy)
    {
        using var services=Provider();var f=new ScoreFormulaDefinition {Name="Version",StrategyKey=key,StrategyVersion=version,PolicyVersion=policy,MaximumScore=100,Components=[Exam(1,"EXAM",1)]};Assert.False(services.GetRequiredService<IScoreCalculationService>().Validate(f).IsValid);
    }
    [Fact]
    public void EligibilityDoesNotSilentlyTurnAnAcademicScoreIntoAnAdmissionOutcome()
    {
        using var services=Provider();var f=new ScoreFormulaDefinition {Name="Eligibility",StrategyKey="WeightedExams",MaximumScore=100,Version=7,DefinitionId=Guid.NewGuid(),FormulaId=123,Components=[Exam(1,"EXAM",1)]};
        var result=services.GetRequiredService<IScoreCalculationService>().Calculate(new(f,new() {Results=[new(1,50)],Eligibility=new(1,"EXAM",0,100,60)}));
        Assert.True(result.IsValid);Assert.False(result.IsEligible);Assert.Equal(50m,result.TotalScore);Assert.Equal(7,result.FormulaVersion);Assert.Equal(f.DefinitionId,result.DefinitionId);Assert.Equal(123,result.FormulaId);Assert.Equal("AcademicInputsOnly",result.EligibilityScope);
    }
    [Fact]
    public void UnsupportedComponentsInvalidScalesAndDuplicateResultsAreRejected()
    {
        using var services=Provider();var engine=services.GetRequiredService<IScoreCalculationService>();
        var f=new ScoreFormulaDefinition {Name="Input checks",StrategyKey="WeightedExams",MaximumScore=100,Components=[Exam(1,"EXAM",1)]};
        Assert.False(engine.Validate(f with {Components=[f.Components[0] with {ResultType="Executable"}]}).IsValid);
        Assert.False(engine.Validate(f with {Components=[f.Components[0] with {MinimumScore=100}]}).IsValid);
        Assert.False(engine.Validate(f with {StrategyKey="ExamAndGrade"}).IsValid);
        Assert.False(engine.Validate(f with {StrategyKey="SpecializedProgram"}).IsValid);
        foreach(var inputs in new[]{new[]{new ScoreInput(1,50),new ScoreInput(1,60)},new[]{new ScoreInput(1,100.0001m)},new[]{new ScoreInput(1,50.12345m)},new[]{new ScoreInput(99,50)}})
            Assert.False(engine.Calculate(new(f,new() {Results=inputs})).IsValid);
    }
    [Fact]
    public void CalculatorHonorsCancellationAndRegistryRejectsDuplicateRegistrations()
    {
        using var services=Provider();using var source=new CancellationTokenSource();source.Cancel();Assert.Throws<OperationCanceledException>(()=>services.GetRequiredService<IScoreCalculationService>().Calculate(new(new(),new()),source.Token));
        Assert.Throws<InvalidOperationException>(()=>new ScoreStrategyResolver([new WeightedExamScoreStrategy(),new WeightedExamScoreStrategy()]));Assert.Equal(4,services.GetRequiredService<IScoreStrategyResolver>().Strategies.Count);
    }
}
