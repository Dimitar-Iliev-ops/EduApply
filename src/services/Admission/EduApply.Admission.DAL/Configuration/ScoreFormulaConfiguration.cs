using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Configuration;

public sealed class ScoreFormulaConfiguration : IEntityTypeConfiguration<ScoreFormula>
{
    public void Configure(EntityTypeBuilder<ScoreFormula> b)
    {
        b.Property(x => x.RowVersion).IsRowVersion();
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.Description).HasMaxLength(2000).IsRequired();
        b.Property(x => x.StrategyKey).HasMaxLength(50).IsRequired();
        b.Property(x=>x.StrategyVersion).HasMaxLength(20).HasDefaultValue("1").IsRequired();
        b.Property(x=>x.PolicyVersion).HasMaxLength(30).HasDefaultValue("FinalOnly-v1").IsRequired();
        b.Property(x=>x.MinimumEntranceScore).HasPrecision(10,4);
        b.HasOne<ExamSubject>().WithMany().HasForeignKey(x=>x.EntranceSubjectId).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.MaximumScore).HasPrecision(12,4);
        b.Property(x => x.RoundingMode).HasMaxLength(20).IsRequired();
        b.HasIndex(x => new { x.DefinitionId, x.Version }).IsUnique();
        b.ToTable("ScoreFormulas", t => {
            t.HasCheckConstraint("CK_Formula_Version", "[Version] > 0");
            t.HasCheckConstraint("CK_Formula_Score", "[MaximumScore] > 0 AND [MaximumScore] <= 1000000 AND [DecimalPlaces] BETWEEN 0 AND 4");
            t.HasCheckConstraint("CK_Formula_Strategy", "LEN([StrategyKey]) > 0 AND LEN([StrategyVersion]) > 0 AND LEN([PolicyVersion]) > 0");
            t.HasCheckConstraint("CK_Formula_Entrance", "([EntranceSubjectId] IS NULL AND [MinimumEntranceScore] IS NULL) OR ([EntranceSubjectId] IS NOT NULL AND [MinimumEntranceScore] IS NOT NULL AND [MinimumEntranceScore] BETWEEN 0 AND 1000)");
            t.HasCheckConstraint("CK_Formula_Rounding", "[RoundingMode] IN ('ToEven','AwayFromZero')");
        });
    }
}
