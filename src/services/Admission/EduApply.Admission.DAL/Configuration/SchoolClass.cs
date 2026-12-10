namespace EduApply.Admission.DAL.Configuration;

public sealed class SchoolClass
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public AdmissionCampaign Campaign { get; set; } = null!;
    public int SchoolId { get; set; }
    public School School { get; set; } = null!;
    public int ProgramId { get; set; }
    public EducationalProgram Program { get; set; } = null!;
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int Capacity { get; set; }
    public bool IsActive { get; set; } = true;
    public int ScoreFormulaId { get; set; }
    public ScoreFormula ScoreFormula { get; set; } = null!;
    public int? EligibilitySubjectId { get; set; }
    public ExamSubject? EligibilitySubject { get; set; }
    public decimal? MinimumEligibilityScore { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
