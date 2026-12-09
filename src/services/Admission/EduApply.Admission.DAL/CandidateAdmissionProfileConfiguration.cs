using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL;
public sealed class CandidateAdmissionProfileConfiguration : IEntityTypeConfiguration<CandidateAdmissionProfile>
{
    public void Configure(EntityTypeBuilder<CandidateAdmissionProfile> builder)
    {
        builder.HasIndex(x => x.IdentitySubjectId).IsUnique();
        builder.Property(x => x.IdentitySubjectId).IsRequired();
        builder.Property(x => x.FullName).IsRequired();
    }
}
