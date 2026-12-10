namespace EduApply.Admission.DAL.Configuration;

public sealed class ScoreFormula
{
    public int Id { get; set; }
    public Guid DefinitionId { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string StrategyKey { get; set; } = "";
    public int Version { get; set; } = 1;
    public decimal MaximumScore { get; set; }
    public int DecimalPlaces { get; set; } = 2;
    public string RoundingMode { get; set; } = "ToEven";
    public bool IsActive { get; set; } = true;
    public ICollection<ScoreFormulaComponent> Components { get; set; } = new List<ScoreFormulaComponent>();
    public byte[] RowVersion { get; set; } = [];
}
