using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Configuration;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.Property(x => x.ActorId).HasMaxLength(450).IsRequired();
        b.Property(x => x.Operation).HasMaxLength(40).IsRequired();
        b.Property(x => x.ResourceType).HasMaxLength(64).IsRequired();
        b.Property(x => x.ResourceId).HasMaxLength(64).IsRequired();
        b.Property(x => x.ChangeInformation).HasMaxLength(2000).IsRequired();
        b.Property(x => x.CorrelationId).HasMaxLength(64).IsRequired();
        b.HasIndex(x => new { x.ResourceType, x.ResourceId, x.CreatedUtc });
        b.ToTable("AuditLogs");
    }
}
