using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Ranking.DAL.Execution;
public sealed class RankingExecutionLogConfiguration : IEntityTypeConfiguration<RankingExecutionLog>
{
 public void Configure(EntityTypeBuilder<RankingExecutionLog> b)
 {
 b.HasKey(x=>x.Id); b.HasOne<RankingRun>().WithMany().HasForeignKey(x=>x.RunId).OnDelete(DeleteBehavior.Restrict);
 b.Property(x=>x.Event).HasMaxLength(50).IsRequired(); b.Property(x=>x.ActorId).HasMaxLength(450).IsRequired();b.Property(x=>x.DetailsJson).IsRequired();
 }
}
