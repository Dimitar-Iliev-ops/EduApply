using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Configuration;

public sealed class ExamSubjectConfiguration : IEntityTypeConfiguration<ExamSubject>
{
    public void Configure(EntityTypeBuilder<ExamSubject> b)
    {
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.Code).HasMaxLength(32).IsRequired();
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.MinimumScore).HasPrecision(10,4);
        b.Property(x => x.MaximumScore).HasPrecision(10,4);
        b.Property(x => x.ResultType).HasConversion<string>().HasMaxLength(16);
        b.HasIndex(x => x.Code).IsUnique();
        b.ToTable("ExamSubjects", t => {
            t.HasCheckConstraint("CK_Subject_Range", "[MinimumScore] >= 0 AND [MaximumScore] > [MinimumScore] AND [MaximumScore] <= 1000");
            t.HasCheckConstraint("CK_Subject_Type", "[ResultType] IN ('ExamScore','Grade')");
        });
    }
}
