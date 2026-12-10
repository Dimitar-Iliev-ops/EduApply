using EduApply.Admission.DAL.Configuration;
namespace EduApply.Admission.BLL.Administration;
internal static class ConfigurationResponses
{
    public static CampaignResponse Campaign(AdmissionCampaign x) => new(x.Id, x.Name, x.AcademicYearStart, x.AdmissionInformation, x.Status.ToString(), x.ConfigurationLockedUtc, Convert.ToBase64String(x.RowVersion));
    public static SchoolResponse School(School x) => new(x.Id,x.Code,x.Name,x.City,x.Description,x.IsActive,Convert.ToBase64String(x.RowVersion));
    public static ProgramResponse Program(EducationalProgram x) => new(x.Id,x.SchoolId,x.Code,x.Name,x.Description,x.Specialty,x.StudyProfile,x.IsActive,Convert.ToBase64String(x.RowVersion));
    public static ClassResponse Class(SchoolClass x) => new(x.Id,x.CampaignId,x.SchoolId,x.ProgramId,x.Code,x.Name,x.Description,x.Capacity,x.IsActive,x.ScoreFormulaId,x.EligibilitySubjectId,x.MinimumEligibilityScore,Convert.ToBase64String(x.RowVersion));
    public static SubjectResponse Subject(ExamSubject x) => new(x.Id,x.Code,x.Name,x.MinimumScore,x.MaximumScore,x.ResultType.ToString(),x.IsActive,Convert.ToBase64String(x.RowVersion));
    public static FormulaComponentResponse Component(ScoreFormulaComponent x) => new(x.SubjectId,x.Subject.Code,x.Subject.Name,x.Subject.ResultType.ToString(),x.Subject.MinimumScore,x.Subject.MaximumScore,x.Sequence,x.Coefficient,x.IsRequired);
    public static FormulaResponse Formula(ScoreFormula x) => new(x.Id,x.DefinitionId,x.Version,x.Name,x.Description,x.StrategyKey,x.MaximumScore,x.DecimalPlaces,x.RoundingMode,x.IsActive,x.Components.OrderBy(c => c.Sequence).Select(Component).ToArray(),Convert.ToBase64String(x.RowVersion),x.StrategyVersion,x.PolicyVersion,x.EntranceSubjectId,x.MinimumEntranceScore);
    public static StageResponse Stage(AdmissionStage x, StageSchedule schedule, bool active) => new(x.Id,x.CampaignId,x.Name,x.Sequence,x.ApplicationsOpenUtc,x.ApplicationsCloseUtc,x.ReviewOpenUtc,x.CorrectionDeadlineUtc,x.ReviewCloseUtc,x.RankingAvailableUtc,x.PublicationNotBeforeUtc,schedule.Window(x,active),Convert.ToBase64String(x.RowVersion));
}
