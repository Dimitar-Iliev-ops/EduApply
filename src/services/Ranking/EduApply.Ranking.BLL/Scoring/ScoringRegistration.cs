using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Ranking.BLL.Scoring;
public static class ScoringRegistration
{
    public static IServiceCollection AddScoreCalculation(this IServiceCollection services)
    {
        services.AddSingleton<IScoreCalculationStrategy,WeightedExamScoreStrategy>();
        services.AddSingleton<IScoreCalculationStrategy,NormalizedWeightedScoreStrategy>();
        services.AddSingleton<IScoreCalculationStrategy,ExamAndGradeScoreStrategy>();
        services.AddSingleton<IScoreCalculationStrategy,SpecializedProgramScoreStrategy>();
        services.AddSingleton<IScoreStrategyResolver,ScoreStrategyResolver>();
        services.AddSingleton<IScoreCalculationService,ScoreCalculationService>();
        services.AddScoped<IScorePreviewService,ScorePreviewService>();
        return services;
    }
}
