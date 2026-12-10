using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL.Configuration;
public sealed class FormulaConfigurationStore(AdmissionDbContext db)
{
    public void Add(ScoreFormula value) => db.Formulas.Add(value);
    public Task<ScoreFormula?> FindAsync(int id, CancellationToken ct) => db.Formulas.Include(x => x.Components).ThenInclude(x => x.Subject).SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<int> LatestVersionAsync(Guid definitionId, CancellationToken ct) => db.Formulas.Where(x => x.DefinitionId == definitionId).MaxAsync(x => x.Version, ct);
    public Task<bool> HasActiveClassesAsync(int id, CancellationToken ct) => db.Classes.AnyAsync(x => x.ScoreFormulaId == id && x.IsActive, ct);
    public Task<ConfigurationPage<ScoreFormula>> ListAsync(ConfigurationQuery query, CancellationToken ct)
    {
        var rows = db.Formulas.AsNoTracking().Include(x => x.Components).ThenInclude(x => x.Subject).AsQueryable();
        if (query.Search is not null) rows = rows.Where(x => x.Name.Contains(query.Search));
        if (query.Active.HasValue) rows = rows.Where(x => x.IsActive == query.Active);
        if (query.DefinitionId.HasValue) rows = rows.Where(x => x.DefinitionId == query.DefinitionId);
        return ConfigurationPaging.ReadAsync(rows, query, ct);
    }
}
