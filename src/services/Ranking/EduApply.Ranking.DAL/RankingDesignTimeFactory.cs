using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace EduApply.Ranking.DAL;
public sealed class RankingDesignTimeFactory : IDesignTimeDbContextFactory<RankingDbContext>
{
    public RankingDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("EDUAPPLY_RANKING_CONNECTION")
            ?? "Server=localhost;Database=RankingDb;Integrated Security=true;TrustServerCertificate=true;Connect Timeout=3";
        return new(new DbContextOptionsBuilder<RankingDbContext>().UseSqlServer(connection).Options);
    }
}
