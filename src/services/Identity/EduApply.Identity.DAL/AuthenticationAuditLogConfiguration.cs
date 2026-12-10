using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Identity.DAL;
public sealed class AuthenticationAuditLogConfiguration : IEntityTypeConfiguration<AuthenticationAuditLog>
{
    public void Configure(EntityTypeBuilder<AuthenticationAuditLog> b)
    {
        b.Property(x => x.UserId).HasMaxLength(450); b.Property(x => x.Event).HasMaxLength(64).IsRequired();
        b.HasIndex(x => new { x.CreatedUtc, x.UserId });
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
