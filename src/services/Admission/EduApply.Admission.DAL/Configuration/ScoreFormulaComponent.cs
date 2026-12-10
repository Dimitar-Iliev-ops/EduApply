namespace EduApply.Admission.DAL.Configuration;

public sealed class ScoreFormulaComponent
{
    public int Id { get; set; }
    public int ScoreFormulaId { get; set; }
    public ScoreFormula ScoreFormula { get; set; } = null!;
    public int SubjectId { get; set; }
    public ExamSubject Subject { get; set; } = null!;
    public int Sequence { get; set; }
    public decimal Coefficient { get; set; }
    public bool IsRequired { get; set; } = true;
}
