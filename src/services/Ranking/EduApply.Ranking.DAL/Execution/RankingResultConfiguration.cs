using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Ranking.DAL.Execution;
public sealed class RankingResultConfiguration : IEntityTypeConfiguration<RankingResult>
{
 public void Configure(EntityTypeBuilder<RankingResult> b)
 {
 b.HasKey(x=>new {x.RunId,x.ApplicationId});
 b.HasOne<RankingCandidateSnapshot>().WithMany().HasForeignKey(x=>new {x.RunId,x.ApplicationId}).OnDelete(DeleteBehavior.Restrict);
 b.HasOne<CalculatedScore>().WithMany().HasForeignKey(x=>new {x.RunId,x.ApplicationId,x.ClassId}).OnDelete(DeleteBehavior.Restrict);
 b.Property(x=>x.Reason).HasMaxLength(60).IsRequired();
 b.ToTable("RankingResults",t=>t.HasCheckConstraint("CK_RankingResult_Assignment","([ClassId] IS NULL AND [PreferencePosition] IS NULL AND [Reason] IN ('NoEligiblePreferences','PreferencesExhausted')) OR ([ClassId] IS NOT NULL AND [PreferencePosition] BETWEEN 1 AND 100 AND [Reason]='Assigned')"));
 }
}
