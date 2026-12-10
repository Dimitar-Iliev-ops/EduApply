using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Ranking;
public sealed class AdmissionRankingSnapshotConfiguration : IEntityTypeConfiguration<AdmissionRankingSnapshot>
{
 public void Configure(EntityTypeBuilder<AdmissionRankingSnapshot> b)
 {
  b.HasKey(x=>x.Id);b.HasIndex(x=>x.RequestId).IsUnique();b.Property(x=>x.RequestHash).HasMaxLength(64).IsRequired();b.Property(x=>x.Sha256).HasMaxLength(64).IsRequired();b.Property(x=>x.PayloadJson).IsRequired();
  b.HasOne<Configuration.AdmissionStage>().WithMany().HasForeignKey(x=>new {x.StageId,x.CampaignId}).HasPrincipalKey(x=>new {x.Id,x.CampaignId}).OnDelete(DeleteBehavior.Restrict);
 }
}
