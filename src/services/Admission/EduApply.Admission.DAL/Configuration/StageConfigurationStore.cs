using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL.Configuration;
public sealed class StageConfigurationStore(AdmissionDbContext db)
{
    public void Add(AdmissionStage value) => db.Stages.Add(value);
    public Task<AdmissionStage?> FindAsync(int id, CancellationToken ct) => db.Stages.Include(x => x.Campaign).SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> OverlapsAsync(AdmissionStage value, CancellationToken ct) => db.Stages.AnyAsync(x => x.CampaignId == value.CampaignId && x.Id != value.Id
        && (x.Sequence == value.Sequence || (x.Sequence < value.Sequence && x.PublicationNotBeforeUtc > value.ApplicationsOpenUtc)
            || (x.Sequence > value.Sequence && value.PublicationNotBeforeUtc > x.ApplicationsOpenUtc)), ct);
    public Task<ConfigurationPage<AdmissionStage>> ListAsync(ConfigurationQuery query, CancellationToken ct)
    {
        var rows = db.Stages.AsNoTracking().Include(x => x.Campaign).AsQueryable();
        if (query.Search is not null) rows = rows.Where(x => x.Name.Contains(query.Search));
        if (query.CampaignId.HasValue) rows = rows.Where(x => x.CampaignId == query.CampaignId);
        return ConfigurationPaging.ReadAsync(rows, query, ct);
    }
}
