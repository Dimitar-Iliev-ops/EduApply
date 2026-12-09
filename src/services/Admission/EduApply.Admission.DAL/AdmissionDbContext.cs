using Microsoft.EntityFrameworkCore;

namespace EduApply.Admission.DAL;
public sealed class AdmissionDbContext(DbContextOptions<AdmissionDbContext> options) : DbContext(options)
{
    public DbSet<CandidateAdmissionProfile> CandidateProfiles => Set<CandidateAdmissionProfile>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AdmissionDbContext).Assembly);
    }
}
