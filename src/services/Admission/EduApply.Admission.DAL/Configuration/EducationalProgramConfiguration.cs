using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Configuration;

public sealed class EducationalProgramConfiguration : IEntityTypeConfiguration<EducationalProgram>
{
    public void Configure(EntityTypeBuilder<EducationalProgram> b)
    {
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.Code).HasMaxLength(32).IsRequired();
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.Description).HasMaxLength(2000).IsRequired();
        b.Property(x => x.Specialty).HasMaxLength(150).IsRequired();
        b.Property(x => x.StudyProfile).HasMaxLength(150).IsRequired();
        b.HasOne(x => x.School).WithMany().HasForeignKey(x => x.SchoolId).OnDelete(DeleteBehavior.Restrict);
        b.HasAlternateKey(x => new { x.Id, x.SchoolId });
        b.HasIndex(x => new { x.SchoolId, x.Code }).IsUnique();
        b.ToTable("EducationalPrograms");
    }
}
