using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Ranking.DAL.Execution;
public sealed class CalculatedScoreConfiguration : IEntityTypeConfiguration<CalculatedScore>
{
 public void Configure(EntityTypeBuilder<CalculatedScore> b)
 {
 b.HasKey(x=>new {x.RunId,x.ApplicationId,x.ClassId});
 b.HasOne<RankingCandidateSnapshot>().WithMany().HasForeignKey(x=>new {x.RunId,x.ApplicationId}).OnDelete(DeleteBehavior.Restrict);
 b.HasOne<RankingClassSnapshot>().WithMany().HasForeignKey(x=>new {x.RunId,x.ClassId}).OnDelete(DeleteBehavior.Restrict);
 b.Property(x=>x.Score).HasPrecision(18,4); b.Property(x=>x.Mathematics).HasPrecision(10,4);b.Property(x=>x.Bulgarian).HasPrecision(10,4);b.Property(x=>x.Grade).HasPrecision(10,4);
 b.Property(x=>x.BreakdownJson).IsRequired(); b.ToTable("CalculatedScores",t=>t.HasCheckConstraint("CK_CalculatedScore_Values","[Score]>=0 AND [PreferencePosition] BETWEEN 1 AND 100"));
 }
}
