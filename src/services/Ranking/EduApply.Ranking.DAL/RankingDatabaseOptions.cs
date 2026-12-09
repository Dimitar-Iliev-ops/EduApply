using System.ComponentModel.DataAnnotations;
namespace EduApply.Ranking.DAL;
public sealed class RankingDatabaseOptions
{
    public string? ConnectionString { get; set; }
    [Range(1, 60)] public int CommandTimeoutSeconds { get; set; } = 10;
}
