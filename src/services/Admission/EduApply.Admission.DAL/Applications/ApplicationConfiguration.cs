using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Applications;
public sealed class ApplicationConfiguration : IEntityTypeConfiguration<Application>
{
    public void Configure(EntityTypeBuilder<Application> b)
    {
        b.ToTable("Applications", t=>{
            t.HasCheckConstraint("CK_Application_Number", "[RegistrationNumber] > 0 AND [Revision] > 0 AND [SubmissionRevision] >= 0");
            t.HasCheckConstraint("CK_Application_Status", "[Status] IN ('Draft','Submitted','UnderReview','Approved','ReturnedForCorrection')");
        });
        b.Property(x=>x.RegistrationNumber).HasDefaultValueSql("NEXT VALUE FOR [ApplicationRegistrationNumbers]").ValueGeneratedOnAdd().Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Throw);
        b.HasIndex(x=>x.RegistrationNumber).IsUnique();
        b.HasIndex(x=>new { x.CandidateProfileId,x.CampaignId }).IsUnique();
        b.HasAlternateKey(x=>new { x.Id,x.CampaignId });
        b.HasOne(x=>x.CandidateProfile).WithMany().HasForeignKey(x=>x.CandidateProfileId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x=>x.Campaign).WithMany().HasForeignKey(x=>x.CampaignId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x=>x.Stage).WithMany().HasForeignKey(x=>new { x.StageId,x.CampaignId }).HasPrincipalKey(x=>new { x.Id,x.CampaignId }).OnDelete(DeleteBehavior.Restrict);
        b.Property(x=>x.Status).HasConversion<string>().HasMaxLength(32);
        b.Property(x=>x.PreviousSchoolName).HasMaxLength(150).IsRequired();
        b.Property(x=>x.AdditionalInformation).HasMaxLength(1000).IsRequired();
        b.Property(x=>x.RowVersion).IsRowVersion();
    }
}
