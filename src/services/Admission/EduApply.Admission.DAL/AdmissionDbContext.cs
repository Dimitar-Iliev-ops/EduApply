using Microsoft.EntityFrameworkCore;

namespace EduApply.Admission.DAL;
public sealed class AdmissionDbContext(DbContextOptions<AdmissionDbContext> options) : DbContext(options)
{
    public DbSet<CandidateAdmissionProfile> CandidateProfiles => Set<CandidateAdmissionProfile>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        foreach (var foreignKey in builder.Model.GetEntityTypes().SelectMany(entity => entity.GetForeignKeys()))
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        builder.ApplyConfigurationsFromAssembly(typeof(AdmissionDbContext).Assembly);
    }
}
