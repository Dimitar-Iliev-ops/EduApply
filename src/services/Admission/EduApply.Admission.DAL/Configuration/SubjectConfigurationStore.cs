using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL.Configuration;
public sealed class SubjectConfigurationStore(AdmissionDbContext db)
{
    public void Add(ExamSubject value) => db.Subjects.Add(value);
    public Task<ExamSubject?> FindAsync(int id, CancellationToken ct) => db.Subjects.SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> HasFormulaReferencesAsync(int id, CancellationToken ct) => db.FormulaComponents.AnyAsync(x => x.SubjectId == id, ct);
    public Task<bool> HasActiveReferencesAsync(int id, CancellationToken ct) => db.FormulaComponents.AnyAsync(x => x.SubjectId == id && x.ScoreFormula.IsActive, ct);
    public Task<bool> HasEligibilityReferencesAsync(int id, CancellationToken ct) => db.Classes.AnyAsync(x => x.EligibilitySubjectId == id, ct);
    public Task<ConfigurationPage<ExamSubject>> ListAsync(ConfigurationQuery query, CancellationToken ct)
    {
        var rows = db.Subjects.AsNoTracking();
        if (query.Search is not null) rows = rows.Where(x => x.Name.Contains(query.Search) || x.Code.Contains(query.Search));
        if (query.Active.HasValue) rows = rows.Where(x => x.IsActive == query.Active);
        return ConfigurationPaging.ReadAsync(rows, query, ct);
    }
}
