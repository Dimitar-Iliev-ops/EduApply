using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL;
public sealed class CandidateAdmissionProfileConfiguration : IEntityTypeConfiguration<CandidateAdmissionProfile>
{
    public void Configure(EntityTypeBuilder<CandidateAdmissionProfile> builder)
    {
        builder.Property(x => x.CreatedUtc).HasColumnType("datetimeoffset(7)").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(x => x.IdentitySubjectId).IsUnique();
        builder.Property(x => x.IdentitySubjectId).HasMaxLength(450).IsRequired().Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Throw);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.Property(x => x.Revision).HasDefaultValue(1L);
        builder.Property(x => x.City).HasMaxLength(100).IsRequired();
        builder.Property(x => x.AddressLine).HasMaxLength(250).IsRequired();
        builder.Property(x => x.FullName).HasMaxLength(150).IsRequired();
    }
}
