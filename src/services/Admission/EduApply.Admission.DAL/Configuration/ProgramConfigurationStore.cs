using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL.Configuration;
public sealed class ProgramConfigurationStore(AdmissionDbContext db)
{
    public void Add(EducationalProgram value) => db.Programs.Add(value);
    public Task<EducationalProgram?> FindAsync(int id, CancellationToken ct) => db.Programs.SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> HasLockedClassesAsync(int id, CancellationToken ct) => db.Classes.AnyAsync(x => x.ProgramId == id && x.Campaign.ConfigurationLockedUtc != null, ct);
    public Task<bool> HasActiveClassesAsync(int id, CancellationToken ct) => db.Classes.AnyAsync(x => x.ProgramId == id && x.IsActive, ct);
    public Task<ConfigurationPage<EducationalProgram>> ListAsync(ConfigurationQuery query, CancellationToken ct)
    {
        var rows = db.Programs.AsNoTracking();
        if (query.Search is not null) rows = rows.Where(x => x.Name.Contains(query.Search) || x.Code.Contains(query.Search) || x.Specialty.Contains(query.Search) || x.StudyProfile.Contains(query.Search));
        if (query.Active.HasValue) rows = rows.Where(x => x.IsActive == query.Active);
        if (query.SchoolId.HasValue) rows = rows.Where(x => x.SchoolId == query.SchoolId);
        return ConfigurationPaging.ReadAsync(rows, query, ct);
    }
}
