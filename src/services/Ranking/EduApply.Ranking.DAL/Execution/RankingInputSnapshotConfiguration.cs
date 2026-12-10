using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Ranking.DAL.Execution;
public sealed class RankingInputSnapshotConfiguration : IEntityTypeConfiguration<RankingInputSnapshot>
{
 public void Configure(EntityTypeBuilder<RankingInputSnapshot> b)
 {
 b.HasKey(x=>x.Id); b.HasIndex(x=>x.RunId).IsUnique();
 b.HasOne<RankingRun>().WithOne().HasForeignKey<RankingInputSnapshot>(x=>x.RunId).OnDelete(DeleteBehavior.Restrict);
 b.Property(x=>x.Sha256).HasMaxLength(64).IsRequired(); b.Property(x=>x.PayloadJson).IsRequired();
 }
}
