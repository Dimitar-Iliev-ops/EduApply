using EduApply.Admission.DAL.Configuration;
using Microsoft.EntityFrameworkCore;

namespace EduApply.Admission.DAL;
public sealed class AdmissionDbContext(DbContextOptions<AdmissionDbContext> options) : DbContext(options)
{
    public DbSet<CandidateAdmissionProfile> CandidateProfiles => Set<CandidateAdmissionProfile>();
    public DbSet<AdmissionCampaign> Campaigns => Set<AdmissionCampaign>();
    public DbSet<AdmissionStage> Stages => Set<AdmissionStage>();
    public DbSet<School> Schools => Set<School>();
    public DbSet<EducationalProgram> Programs => Set<EducationalProgram>();
    public DbSet<SchoolClass> Classes => Set<SchoolClass>();
    public DbSet<ExamSubject> Subjects => Set<ExamSubject>();
    public DbSet<ScoreFormula> Formulas => Set<ScoreFormula>();
    public DbSet<ScoreFormulaComponent> FormulaComponents => Set<ScoreFormulaComponent>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        foreach (var foreignKey in builder.Model.GetEntityTypes().SelectMany(entity => entity.GetForeignKeys()))
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        builder.ApplyConfigurationsFromAssembly(typeof(AdmissionDbContext).Assembly);
    }
}
