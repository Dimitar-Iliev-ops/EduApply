using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Applications;
public sealed class ApplicationStatusHistoryConfiguration : IEntityTypeConfiguration<ApplicationStatusHistory>
{
    public void Configure(EntityTypeBuilder<ApplicationStatusHistory> b)
    {
        b.ToTable("ApplicationStatusHistory");
        b.HasOne(x=>x.Application).WithMany(x=>x.History).HasForeignKey(x=>x.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x=>x.FromStatus).HasConversion<string>().HasMaxLength(32);
        b.Property(x=>x.ToStatus).HasConversion<string>().HasMaxLength(32);
        b.Property(x=>x.ActorId).HasMaxLength(450).IsRequired();
        b.Property(x=>x.Reason).HasMaxLength(1000).IsRequired();
        b.HasIndex(x=>new { x.ApplicationId,x.Id });
    }
}
