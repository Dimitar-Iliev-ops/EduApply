using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL.Configuration;
public sealed class SchoolConfigurationStore(AdmissionDbContext db)
{
    public void Add(School value) => db.Schools.Add(value);
    public Task<School?> FindAsync(int id, CancellationToken ct) => db.Schools.SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> HasLockedClassesAsync(int id, CancellationToken ct) => db.Classes.AnyAsync(x => x.SchoolId == id && x.Campaign.ConfigurationLockedUtc != null, ct);
    public Task<bool> HasActiveProgramsAsync(int id, CancellationToken ct) => db.Programs.AnyAsync(x => x.SchoolId == id && x.IsActive, ct);
    public Task<ConfigurationPage<School>> ListAsync(ConfigurationQuery query, CancellationToken ct)
    {
        var rows = db.Schools.AsNoTracking();
        if (query.Search is not null) rows = rows.Where(x => x.Name.Contains(query.Search) || x.Code.Contains(query.Search) || x.City.Contains(query.Search));
        if (query.Active.HasValue) rows = rows.Where(x => x.IsActive == query.Active);
        return ConfigurationPaging.ReadAsync(rows, query, ct);
    }
}
