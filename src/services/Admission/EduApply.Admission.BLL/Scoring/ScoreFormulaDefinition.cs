namespace EduApply.Admission.BLL.Scoring;
public sealed record ScoreFormulaDefinition
{
    public int? FormulaId {get;init;}
    public Guid? DefinitionId {get;init;}
    public int Version {get;init;}=1;
    public string Name {get;init;}="";
    public string StrategyKey {get;init;}="";
    public string StrategyVersion {get;init;}="1";
    public string PolicyVersion {get;init;}="FinalOnly-v1";
    public decimal MaximumScore {get;init;}
    public int DecimalPlaces {get;init;}=2;
    public string RoundingMode {get;init;}="ToEven";
    public int? EntranceSubjectId {get;init;}
    public decimal? MinimumEntranceScore {get;init;}
    public IReadOnlyList<ScoreFormulaComponentDefinition> Components {get;init;}=[];
}
