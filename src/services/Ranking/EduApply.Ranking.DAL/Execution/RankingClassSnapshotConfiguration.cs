using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Ranking.DAL.Execution;
public sealed class RankingClassSnapshotConfiguration : IEntityTypeConfiguration<RankingClassSnapshot>
{
 public void Configure(EntityTypeBuilder<RankingClassSnapshot> b)
 {
 b.HasKey(x=>new {x.RunId,x.ClassId});
 b.HasOne<RankingRun>().WithMany().HasForeignKey(x=>x.RunId).OnDelete(DeleteBehavior.Restrict);
 b.Property(x=>x.Name).HasMaxLength(150).IsRequired(); b.Property(x=>x.InputJson).IsRequired();
 b.ToTable("RankingClassSnapshots",t=>t.HasCheckConstraint("CK_RankingClass_Capacity","[ClassId]>0 AND [AvailableCapacity] BETWEEN 0 AND 1000"));
 }
}
