using EduApply.Ranking.BLL.Scoring;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Ranking.Tests;
public sealed class ScoreExtensionAndEntryPointTests
{
    [Fact]
    public void NewImplementationAndRegistrationExtendTheExistingCalculator()
    {
        var registrations=new ServiceCollection().AddScoreCalculation();registrations.AddSingleton<IScoreCalculationStrategy,QuadraticTestStrategy>();
        using var services=registrations.BuildServiceProvider();var resolver=services.GetRequiredService<IScoreStrategyResolver>();
        Assert.Equal(5,resolver.Strategies.Count);Assert.IsType<QuadraticTestStrategy>(resolver.Resolve("TestQuadratic","1"));Assert.Null(resolver.Resolve("TestQuadratic","2"));
        var f=new ScoreFormulaDefinition {Name="Extension",StrategyKey="TestQuadratic",MaximumScore=100,Components=[new(1,"EXAM","Exam","ExamScore",0,100,1,1)]};
        var result=services.GetRequiredService<IScoreCalculationService>().Calculate(new(f,new() {Results=[new(1,50)]}));Assert.Equal(25m,result.TotalScore);
    }
    [Fact]
    public void PreviewAdapterAndDirectRankingCalculatorReturnIdenticalCanonicalResults()
    {
        using var services=new ServiceCollection().AddScoreCalculation().BuildServiceProvider();var calculator=services.GetRequiredService<IScoreCalculationService>();
        var preview=new ScorePreviewService(new ScoringTestActor(),calculator,services.GetRequiredService<IScoreStrategyResolver>());
        var f=new ScoreFormulaDefinition {Name="Same engine",StrategyKey="WeightedExams",MaximumScore=100,Version=8,Components=[new(1,"EXAM","Exam","ExamScore",0,100,1,1)]};
        var request=new ScoreCalculationRequest(f,new() {Results=[new(1,85.125m)]});
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(calculator.Calculate(request)),System.Text.Json.JsonSerializer.Serialize(preview.Preview(new() {Items=[request]},CancellationToken.None).Results.Single()));
        Assert.Throws<EduApply.ServiceDefaults.Security.ApiFailureException>(()=>new ScorePreviewService(new ScoringTestActor(false),calculator,services.GetRequiredService<IScoreStrategyResolver>()).Preview(new() {Items=[request]},CancellationToken.None));
    }
    [Theory]
    [InlineData(-1,"ToEven")] [InlineData(5,"AwayFromZero")] [InlineData(2,"ToZero")]
    public void NumericPolicyNeverFallsBackForUnsupportedParameters(int places,string mode)=>Assert.Throws<ArgumentOutOfRangeException>(()=>ScoreRoundingPolicy.Apply(1.005m,places,mode));
}
