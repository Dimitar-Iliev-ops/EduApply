using EduApply.Admission.DAL.Applications;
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
    public DbSet<EduApply.Admission.DAL.Reviews.ApplicationReview> ApplicationReviews => Set<EduApply.Admission.DAL.Reviews.ApplicationReview>();
    public DbSet<Application> Applications => Set<Application>();
    public DbSet<ExamResult> ExamResults => Set<ExamResult>();
    public DbSet<ApplicationPreference> ApplicationPreferences => Set<ApplicationPreference>();
    public DbSet<ApplicationDocument> ApplicationDocuments => Set<ApplicationDocument>();
    public DbSet<ApplicationStatusHistory> ApplicationStatusHistory => Set<ApplicationStatusHistory>();
    public DbSet<ApplicationSubmissionSnapshot> SubmissionSnapshots => Set<ApplicationSubmissionSnapshot>();
    public override Task<int> SaveChangesAsync(CancellationToken ct=default)
    {
        if(ChangeTracker.Entries<Ranking.AdmissionRankingSnapshot>().Any(e=>e.State is EntityState.Modified or EntityState.Deleted)) throw new InvalidOperationException("Ranking source snapshots are append-only.");
        return base.SaveChangesAsync(ct);
    }
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasSequence<long>("ApplicationRegistrationNumbers").StartsAt(1).IncrementsBy(1);
        foreach (var foreignKey in builder.Model.GetEntityTypes().SelectMany(entity => entity.GetForeignKeys()))
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        builder.ApplyConfigurationsFromAssembly(typeof(AdmissionDbContext).Assembly);
    }
}
