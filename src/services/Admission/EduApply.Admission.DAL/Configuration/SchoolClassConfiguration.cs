using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Configuration;

public sealed class SchoolClassConfiguration : IEntityTypeConfiguration<SchoolClass>
{
    public void Configure(EntityTypeBuilder<SchoolClass> b)
    {
        b.HasAlternateKey(x => new { x.Id, x.CampaignId });
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.Code).HasMaxLength(32).IsRequired();
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.Description).HasMaxLength(2000).IsRequired();
        b.Property(x => x.MinimumEligibilityScore).HasPrecision(10,4);
        b.HasOne(x => x.EligibilitySubject).WithMany().HasForeignKey(x => x.EligibilitySubjectId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Campaign).WithMany().HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.School).WithMany().HasForeignKey(x => x.SchoolId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Program).WithMany().HasForeignKey(x => new { x.ProgramId, x.SchoolId }).HasPrincipalKey(x => new { x.Id, x.SchoolId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ScoreFormula).WithMany().HasForeignKey(x => x.ScoreFormulaId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CampaignId, x.Code }).IsUnique();
        b.ToTable("SchoolClasses", t => {
            t.HasCheckConstraint("CK_Class_Capacity", "[Capacity] BETWEEN 1 AND 1000");
            t.HasCheckConstraint("CK_Class_Grade", "([EligibilitySubjectId] IS NULL AND [MinimumEligibilityScore] IS NULL) OR ([EligibilitySubjectId] IS NOT NULL AND [MinimumEligibilityScore] IS NOT NULL AND [MinimumEligibilityScore] BETWEEN 0 AND 1000)");
        });
    }
}
