using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Ranking.DAL.Execution;
public sealed class RankingRunConfiguration : IEntityTypeConfiguration<RankingRun>
{
 public void Configure(EntityTypeBuilder<RankingRun> b)
 {
 b.HasKey(x=>x.Id); b.HasIndex(x=>new {x.CampaignId,x.StageId,x.Version}).IsUnique();
 b.HasIndex(x=>x.RequestId).IsUnique(); b.HasIndex(x=>x.CampaignId).IsUnique().HasFilter("[PublishedUtc] IS NOT NULL");
 b.Property(x=>x.RequestHash).HasMaxLength(64).IsRequired(); b.Property(x=>x.AdministratorId).HasMaxLength(450).IsRequired();
 b.Property(x=>x.PublishedBy).HasMaxLength(450); b.Property(x=>x.FailureCode).HasMaxLength(100);
 b.Property(x=>x.Status).HasMaxLength(15).IsRequired(); b.Property(x=>x.RowVersion).IsRowVersion();
 b.ToTable("RankingRuns",t=>{t.HasCheckConstraint("CK_Run_Identity","[CampaignId]>0 AND [StageId]>0 AND [Version]>0");
 t.HasCheckConstraint("CK_Run_Status","[Status] IN ('Pending','Running','Completed','Failed','Published')");
 t.HasCheckConstraint("CK_Run_Publication","([Status]='Published' AND [PublishedUtc] IS NOT NULL AND [PublishedBy] IS NOT NULL AND [CompletedUtc] IS NOT NULL) OR ([Status]<>'Published' AND [PublishedUtc] IS NULL AND [PublishedBy] IS NULL)");});
 }
}
