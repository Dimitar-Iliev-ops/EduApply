using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Reviews;
public sealed class ApplicationReviewConfiguration : IEntityTypeConfiguration<ApplicationReview>
{
    public void Configure(EntityTypeBuilder<ApplicationReview> b)
    {
        b.ToTable("ApplicationReviews", t=>t.HasCheckConstraint("CK_Review_State", "([Status]='InProgress' AND [Decision] IS NULL AND [CompletedUtc] IS NULL AND [Comment]='') OR ([Status]='Completed' AND [Decision] IS NOT NULL AND [Decision] IN ('Approved','ReturnedForCorrection') AND [CompletedUtc] IS NOT NULL AND [CompletedUtc]>=[StartedUtc] AND ([Decision]<>'ReturnedForCorrection' OR LEN(LTRIM(RTRIM([Comment])))>=10))"));
        b.HasOne(x=>x.Application).WithMany(x=>x.Reviews).HasForeignKey(x=>x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x=>x.Submission).WithMany().HasForeignKey(x=>new {x.ApplicationId,x.SubmissionRevision}).HasPrincipalKey(x=>new {x.ApplicationId,x.Revision}).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>new {x.ApplicationId,x.SubmissionRevision}).IsUnique();
        b.Property(x=>x.ReviewerId).HasMaxLength(450).IsRequired().Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        b.Property(x=>x.Status).HasConversion<string>().HasMaxLength(16);
        b.Property(x=>x.Decision).HasConversion<string>().HasMaxLength(32);
        b.Property(x=>x.Comment).HasMaxLength(1000).IsRequired();
        b.Property(x=>x.RowVersion).IsRowVersion();
        b.HasIndex(x=>new {x.ReviewerId,x.StartedUtc});
    }
}
