using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Applications;
public sealed class ApplicationDocumentConfiguration : IEntityTypeConfiguration<ApplicationDocument>
{
    public void Configure(EntityTypeBuilder<ApplicationDocument> b)
    {
        b.ToTable("ApplicationDocuments",t=>{
            t.HasCheckConstraint("CK_Document_Size","[Length] BETWEEN 1 AND 5242880");
            t.HasCheckConstraint("CK_Document_Category","[Category] IN ('EducationCertificate','SupportingDocument')");
        });
        b.HasOne(x=>x.Application).WithMany(x=>x.Documents).HasForeignKey(x=>x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x=>x.StorageKey).IsUnique();
        b.HasIndex(x=>new { x.ApplicationId,x.Category }).IsUnique().HasFilter("[RemovedUtc] IS NULL AND [Category] = 'EducationCertificate'");
        b.Property(x=>x.Category).HasMaxLength(32).IsRequired();
        b.Property(x=>x.FileName).HasMaxLength(150).IsRequired();
        b.Property(x=>x.ContentType).HasMaxLength(32).IsRequired();
        b.Property(x=>x.Sha256).HasMaxLength(64).IsUnicode(false).IsRequired();
    }
}
