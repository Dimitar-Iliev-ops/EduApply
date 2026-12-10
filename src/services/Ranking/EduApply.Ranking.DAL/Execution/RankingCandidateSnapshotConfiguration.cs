using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Ranking.DAL.Execution;
public sealed class RankingCandidateSnapshotConfiguration : IEntityTypeConfiguration<RankingCandidateSnapshot>
{
 public void Configure(EntityTypeBuilder<RankingCandidateSnapshot> b)
 {
 b.HasKey(x=>new {x.RunId,x.ApplicationId}); b.HasIndex(x=>new {x.RunId,x.RegistrationNumber}).IsUnique();
 b.HasIndex(x=>new {x.RunId,x.IdentitySubjectId}).IsUnique();
 b.HasOne<RankingRun>().WithMany().HasForeignKey(x=>x.RunId).OnDelete(DeleteBehavior.Restrict);
 b.Property(x=>x.IdentitySubjectId).HasMaxLength(450).IsRequired(); b.Property(x=>x.InputJson).IsRequired();
 b.ToTable("RankingCandidateSnapshots",t=>t.HasCheckConstraint("CK_RankingCandidate_Identity","[ApplicationId]>0 AND [RegistrationNumber]>0"));
 }
}
