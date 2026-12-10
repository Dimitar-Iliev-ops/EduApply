using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Identity.DAL;
public sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> b)
    {
        b.HasKey(x => x.UserId); b.Property(x => x.UserId).HasMaxLength(450);
        b.Property(x => x.FirstName).HasMaxLength(70).IsRequired(); b.Property(x => x.LastName).HasMaxLength(70).IsRequired();
        b.HasOne<ApplicationUser>().WithOne().HasForeignKey<UserProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.CreatedUtc).HasColumnType("datetimeoffset(7)");
    }
}
