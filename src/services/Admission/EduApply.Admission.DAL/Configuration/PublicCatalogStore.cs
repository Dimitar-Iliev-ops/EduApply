using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL.Configuration;
public sealed class PublicCatalogStore(AdmissionDbContext db)
{
    private IQueryable<SchoolClass> VisibleClasses(ConfigurationQuery query)
    {
        var rows=db.Classes.Where(x=>x.IsActive && x.Campaign.Status==CampaignStatus.Active && x.School.IsActive && x.Program.IsActive && x.ScoreFormula.IsActive);
        if (query.CampaignId.HasValue) rows=rows.Where(x=>x.CampaignId==query.CampaignId);
        if (query.SchoolId.HasValue) rows=rows.Where(x=>x.SchoolId==query.SchoolId);
        return rows;
    }
    private IQueryable<AdmissionCampaign> Campaigns(ConfigurationQuery query)
    {
        var rows=db.Campaigns.AsNoTracking().Include(x=>x.Stages).AsQueryable();
        rows=rows.Where(x=>x.Status==CampaignStatus.Active);
        if (query.CampaignId.HasValue) rows=rows.Where(x=>x.Id==query.CampaignId);
        var visible=VisibleClasses(query);
        if (query.SchoolId.HasValue) rows=rows.Where(x=>visible.Any(c=>c.CampaignId==x.Id));
        if (query.Search is not null) rows=rows.Where(x=>x.Name.Contains(query.Search));
        return rows;
    }
    private IQueryable<School> Schools(ConfigurationQuery query)
    {
        var visible=VisibleClasses(query);
        var rows=db.Schools.AsNoTracking().Where(x=>x.IsActive && visible.Any(c=>c.SchoolId==x.Id));
        if (query.Search is not null) rows=rows.Where(x=>x.Name.Contains(query.Search) || x.Code.Contains(query.Search) || x.City.Contains(query.Search));
        return rows;
    }
    private IQueryable<EducationalProgram> Programs(ConfigurationQuery query)
    {
        var visible=VisibleClasses(query);
        var rows=db.Programs.AsNoTracking().Where(x=>x.IsActive && visible.Any(c=>c.ProgramId==x.Id));
        if (query.Search is not null) rows=rows.Where(x=>x.Name.Contains(query.Search) || x.Code.Contains(query.Search) || x.Specialty.Contains(query.Search) || x.StudyProfile.Contains(query.Search));
        return rows;
    }
    private IQueryable<SchoolClass> Classes(ConfigurationQuery query)
    {
        var rows=VisibleClasses(query).AsNoTracking().Include(x=>x.School).Include(x=>x.Program).Include(x=>x.ScoreFormula).ThenInclude(x=>x.Components).ThenInclude(x=>x.Subject).AsQueryable();
        if (query.Search is not null) rows=rows.Where(x=>x.Name.Contains(query.Search) || x.Code.Contains(query.Search));
        return rows;
    }
    private IQueryable<ScoreFormula> Formulas(ConfigurationQuery query)
    {
        var visible=VisibleClasses(query);
        var rows=db.Formulas.AsNoTracking().Include(x=>x.Components).ThenInclude(x=>x.Subject).Where(x=>x.IsActive && visible.Any(c=>c.ScoreFormulaId==x.Id));
        if (query.Search is not null) rows=rows.Where(x=>x.Name.Contains(query.Search));
        return rows;
    }
    private IQueryable<ExamSubject> Subjects(ConfigurationQuery query)
    {
        var visible=VisibleClasses(query);
        var rows=db.Subjects.AsNoTracking().Where(x=>x.IsActive && visible.Any(c=>c.EligibilitySubjectId==x.Id || c.ScoreFormula.Components.Any(i=>i.SubjectId==x.Id)));
        if (query.Search is not null) rows=rows.Where(x=>x.Name.Contains(query.Search) || x.Code.Contains(query.Search));
        return rows;
    }
    private static readonly ConfigurationQuery DetailQuery=new(1,1,null,"id",false);
    public Task<ConfigurationPage<AdmissionCampaign>> ListCampaignsAsync(ConfigurationQuery query, CancellationToken ct) => ConfigurationPaging.ReadAsync(Campaigns(query),query,ct);
    public Task<AdmissionCampaign?> CampaignAsync(int id,CancellationToken ct) => Campaigns(DetailQuery).SingleOrDefaultAsync(x=>x.Id==id,ct);
    public Task<ConfigurationPage<School>> ListSchoolsAsync(ConfigurationQuery query, CancellationToken ct) => ConfigurationPaging.ReadAsync(Schools(query),query,ct);
    public Task<School?> SchoolAsync(int id,CancellationToken ct) => Schools(DetailQuery).SingleOrDefaultAsync(x=>x.Id==id,ct);
    public Task<ConfigurationPage<EducationalProgram>> ListProgramsAsync(ConfigurationQuery query, CancellationToken ct) => ConfigurationPaging.ReadAsync(Programs(query),query,ct);
    public Task<EducationalProgram?> ProgramAsync(int id,CancellationToken ct) => Programs(DetailQuery).SingleOrDefaultAsync(x=>x.Id==id,ct);
    public Task<ConfigurationPage<SchoolClass>> ListClassesAsync(ConfigurationQuery query, CancellationToken ct) => ConfigurationPaging.ReadAsync(Classes(query),query,ct);
    public Task<SchoolClass?> ClassAsync(int id,CancellationToken ct) => Classes(DetailQuery).SingleOrDefaultAsync(x=>x.Id==id,ct);
    public Task<ConfigurationPage<ScoreFormula>> ListFormulasAsync(ConfigurationQuery query, CancellationToken ct) => ConfigurationPaging.ReadAsync(Formulas(query),query,ct);
    public Task<ScoreFormula?> FormulaAsync(int id,CancellationToken ct) => Formulas(DetailQuery).SingleOrDefaultAsync(x=>x.Id==id,ct);
    public Task<ConfigurationPage<ExamSubject>> ListSubjectsAsync(ConfigurationQuery query, CancellationToken ct) => ConfigurationPaging.ReadAsync(Subjects(query),query,ct);
    public Task<ExamSubject?> SubjectAsync(int id,CancellationToken ct) => Subjects(DetailQuery).SingleOrDefaultAsync(x=>x.Id==id,ct);
}
