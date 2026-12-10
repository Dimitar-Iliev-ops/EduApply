using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Configuration;

public sealed class AdmissionStageConfiguration : IEntityTypeConfiguration<AdmissionStage>
{
    public void Configure(EntityTypeBuilder<AdmissionStage> b)
    {
        b.HasAlternateKey(x => new { x.Id, x.CampaignId });
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.HasOne(x => x.Campaign).WithMany(x => x.Stages).HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CampaignId, x.Sequence }).IsUnique();
        b.ToTable("AdmissionStages", t => {
            t.HasCheckConstraint("CK_Stage_Sequence", "[Sequence] > 0");
            t.HasCheckConstraint("CK_Stage_Dates", "[ApplicationsOpenUtc] < [ApplicationsCloseUtc] AND [ApplicationsCloseUtc] <= [ReviewOpenUtc] AND [ReviewOpenUtc] < [CorrectionDeadlineUtc] AND [CorrectionDeadlineUtc] <= [ReviewCloseUtc] AND [ReviewCloseUtc] <= [RankingAvailableUtc] AND [RankingAvailableUtc] <= [PublicationNotBeforeUtc]");
            t.HasCheckConstraint("CK_Stage_Utc", "DATEPART(TZOFFSET,[ApplicationsOpenUtc])=0 AND DATEPART(TZOFFSET,[ApplicationsCloseUtc])=0 AND DATEPART(TZOFFSET,[ReviewOpenUtc])=0 AND DATEPART(TZOFFSET,[CorrectionDeadlineUtc])=0 AND DATEPART(TZOFFSET,[ReviewCloseUtc])=0 AND DATEPART(TZOFFSET,[RankingAvailableUtc])=0 AND DATEPART(TZOFFSET,[PublicationNotBeforeUtc])=0");
        });
    }
}
