namespace EduApply.Ranking.BLL.Scoring;
public sealed class ScoreStrategyResolver : IScoreStrategyResolver
{
    private readonly IReadOnlyDictionary<(string Key,string Version),IScoreCalculationStrategy> strategies;
    public ScoreStrategyResolver(IEnumerable<IScoreCalculationStrategy> implementations)
    {
        var all=implementations.ToArray();
        if(all.GroupBy(x=>(x.Key,x.Version)).Any(x=>x.Count()!=1)) throw new InvalidOperationException("Strategy keys/versions must be unique.");
        strategies=all.ToDictionary(x=>(x.Key,x.Version));
    }
    public IScoreCalculationStrategy? Resolve(string key,string version)=>strategies.GetValueOrDefault((key,version));
    public IReadOnlyList<ScoreStrategyDescriptor> Strategies=>strategies.Values.OrderBy(x=>x.Key,StringComparer.Ordinal).ThenBy(x=>x.Version,StringComparer.Ordinal).Select(x=>new ScoreStrategyDescriptor(x.Key,x.Version,x.Name,x.Description)).ToArray();
}
