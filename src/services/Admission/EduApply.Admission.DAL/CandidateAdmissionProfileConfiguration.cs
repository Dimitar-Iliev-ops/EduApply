using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL;
public sealed class CandidateAdmissionProfileConfiguration : IEntityTypeConfiguration<CandidateAdmissionProfile>
{
    public void Configure(EntityTypeBuilder<CandidateAdmissionProfile> builder)
    {
        builder.Property(x => x.CreatedUtc).HasColumnType("datetimeoffset(7)").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(x => x.IdentitySubjectId).IsUnique();
        builder.Property(x => x.IdentitySubjectId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
    }
}
