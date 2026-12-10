using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Applications;
public sealed class ApplicationSubmissionSnapshotConfiguration : IEntityTypeConfiguration<ApplicationSubmissionSnapshot>
{
    public void Configure(EntityTypeBuilder<ApplicationSubmissionSnapshot> b)
    {
        b.ToTable("ApplicationSubmissionSnapshots");
        b.HasOne(x=>x.Application).WithMany(x=>x.Submissions).HasForeignKey(x=>x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>new { x.ApplicationId,x.Revision }).IsUnique();
        b.HasIndex(x=>new { x.ApplicationId,x.RequestId }).IsUnique();
        b.Property(x=>x.Command).HasMaxLength(16).IsRequired();
        b.Property(x=>x.SourceRowVersion).HasMaxLength(16).IsRequired();
        b.Property(x=>x.CandidateName).HasMaxLength(141).HasComputedColumnSql("CONVERT(nvarchar(141),COALESCE(JSON_VALUE([PayloadJson],'$.PersonalInformation.FirstName'),N'')+N' '+COALESCE(JSON_VALUE([PayloadJson],'$.PersonalInformation.LastName'),N''))",stored:true);
        b.Property(x=>x.PayloadJson).IsRequired();
        b.ToTable(t=>t.HasCheckConstraint("CK_Submission_Json","ISJSON([PayloadJson]) = 1 AND [Revision] > 0"));
    }
}
