using Microsoft.EntityFrameworkCore;

namespace EduApply.Ranking.DAL;
public sealed class RankingDbContext(DbContextOptions<RankingDbContext> options) : DbContext(options)
{
    public DbSet<Execution.RankingRun> Runs => Set<Execution.RankingRun>();
    public DbSet<Execution.RankingInputSnapshot> InputSnapshots => Set<Execution.RankingInputSnapshot>();
    public DbSet<Execution.RankingCandidateSnapshot> Candidates => Set<Execution.RankingCandidateSnapshot>();
    public DbSet<Execution.RankingClassSnapshot> Classes => Set<Execution.RankingClassSnapshot>();
    public DbSet<Execution.CalculatedScore> Scores => Set<Execution.CalculatedScore>();
    public DbSet<Execution.RankingResult> Results => Set<Execution.RankingResult>();
    public DbSet<Execution.RankingExecutionLog> ExecutionLogs => Set<Execution.RankingExecutionLog>();
    public override Task<int> SaveChangesAsync(CancellationToken ct=default)
    {
        if(ChangeTracker.Entries().Any(e=>e.Entity is Execution.RankingInputSnapshot or Execution.RankingCandidateSnapshot or Execution.RankingClassSnapshot or Execution.CalculatedScore or Execution.RankingResult or Execution.RankingExecutionLog
            && e.State is EntityState.Modified or EntityState.Deleted)) throw new InvalidOperationException("Ranking evidence is append-only.");
        return base.SaveChangesAsync(ct);
    }
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        foreach (var foreignKey in builder.Model.GetEntityTypes().SelectMany(entity => entity.GetForeignKeys()))
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        builder.ApplyConfigurationsFromAssembly(typeof(RankingDbContext).Assembly);
    }
}
