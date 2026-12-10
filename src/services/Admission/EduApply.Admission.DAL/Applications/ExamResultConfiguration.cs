using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Applications;
public sealed class ExamResultConfiguration : IEntityTypeConfiguration<ExamResult>
{
    public void Configure(EntityTypeBuilder<ExamResult> b)
    {
        b.ToTable("ExamResults",t=>t.HasCheckConstraint("CK_ExamResult_Score","[Score] BETWEEN 0 AND 1000"));
        b.HasOne(x=>x.Application).WithMany(x=>x.ExamResults).HasForeignKey(x=>x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x=>x.Subject).WithMany().HasForeignKey(x=>x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>new { x.ApplicationId,x.SubjectId }).IsUnique();
        b.Property(x=>x.Score).HasPrecision(10,4);
    }
}
