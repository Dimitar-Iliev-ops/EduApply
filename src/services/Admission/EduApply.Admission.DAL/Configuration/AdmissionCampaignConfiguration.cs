using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Configuration;

public sealed class AdmissionCampaignConfiguration : IEntityTypeConfiguration<AdmissionCampaign>
{
    public void Configure(EntityTypeBuilder<AdmissionCampaign> b)
    {
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.AdmissionInformation).HasMaxLength(2000).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
        b.HasIndex(x => new { x.AcademicYearStart, x.Name }).IsUnique();
        b.ToTable("AdmissionCampaigns", t => {
            t.HasCheckConstraint("CK_Campaign_Year", "[AcademicYearStart] BETWEEN 2000 AND 2200");
            t.HasCheckConstraint("CK_Campaign_State", "[Status] IN ('Draft','Active','Archived') AND ([Status] <> 'Active' OR [ConfigurationLockedUtc] IS NOT NULL)");
        });
    }
}
