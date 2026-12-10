using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Applications;
public sealed class ApplicationPreferenceConfiguration : IEntityTypeConfiguration<ApplicationPreference>
{
    public void Configure(EntityTypeBuilder<ApplicationPreference> b)
    {
        b.ToTable("ApplicationPreferences",t=>t.HasCheckConstraint("CK_Preference_Position","[Position] BETWEEN 1 AND 100"));
        b.HasOne(x=>x.Application).WithMany(x=>x.Preferences).HasForeignKey(x=>new { x.ApplicationId,x.CampaignId }).HasPrincipalKey(x=>new { x.Id,x.CampaignId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x=>x.Class).WithMany().HasForeignKey(x=>new { x.ClassId,x.CampaignId }).HasPrincipalKey(x=>new { x.Id,x.CampaignId }).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>new { x.ApplicationId,x.ClassId }).IsUnique();
        b.HasIndex(x=>new { x.ApplicationId,x.Position }).IsUnique();
    }
}
