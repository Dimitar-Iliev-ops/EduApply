using Microsoft.EntityFrameworkCore;

namespace EduApply.Ranking.DAL;
public sealed class RankingDbContext(DbContextOptions<RankingDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(RankingDbContext).Assembly);
    }
}
