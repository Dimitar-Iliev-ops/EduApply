using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL.Configuration;
public sealed class ClassConfigurationStore(AdmissionDbContext db)
{
    public void Add(SchoolClass value) => db.Classes.Add(value);
    public Task<SchoolClass?> FindAsync(int id, CancellationToken ct) => db.Classes.SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<ConfigurationPage<SchoolClass>> ListAsync(ConfigurationQuery query, CancellationToken ct)
    {
        var rows = db.Classes.AsNoTracking();
        if (query.Search is not null) rows = rows.Where(x => x.Name.Contains(query.Search) || x.Code.Contains(query.Search));
        if (query.Active.HasValue) rows = rows.Where(x => x.IsActive == query.Active);
        if (query.CampaignId.HasValue) rows = rows.Where(x => x.CampaignId == query.CampaignId);
        if (query.SchoolId.HasValue) rows = rows.Where(x => x.SchoolId == query.SchoolId);
        return ConfigurationPaging.ReadAsync(rows, query, ct);
    }
}
