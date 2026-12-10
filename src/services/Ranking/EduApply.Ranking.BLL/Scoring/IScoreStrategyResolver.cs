namespace EduApply.Ranking.BLL.Scoring;
public interface IScoreStrategyResolver
{
    IScoreCalculationStrategy? Resolve(string key,string version);
    IReadOnlyList<ScoreStrategyDescriptor> Strategies {get;}
}
