using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace EduApply.Admission.DAL.Configuration;

public sealed class ScoreFormulaComponentConfiguration : IEntityTypeConfiguration<ScoreFormulaComponent>
{
    public void Configure(EntityTypeBuilder<ScoreFormulaComponent> b)
    {
        b.Property(x => x.Coefficient).HasPrecision(10,4);
        b.HasOne(x => x.ScoreFormula).WithMany(x => x.Components).HasForeignKey(x => x.ScoreFormulaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ScoreFormulaId, x.SubjectId }).IsUnique();
        b.HasIndex(x => new { x.ScoreFormulaId, x.Sequence }).IsUnique();
        b.ToTable("ScoreFormulaComponents", t => {
            t.HasCheckConstraint("CK_Component_Coefficient", "[Coefficient] > 0 AND [Coefficient] <= 100");
            t.HasCheckConstraint("CK_Component_Required", "[IsRequired] = 1 AND [Sequence] > 0");
        });
    }
}
