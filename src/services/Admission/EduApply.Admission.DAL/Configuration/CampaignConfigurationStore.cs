using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL.Configuration;
public sealed class CampaignConfigurationStore(AdmissionDbContext db)
{
    public void Add(AdmissionCampaign value) => db.Campaigns.Add(value);
    public Task<AdmissionCampaign?> FindAsync(int id, CancellationToken ct) => db.Campaigns.SingleOrDefaultAsync(x => x.Id == id, ct);
    public Task<List<AdmissionStage>> StagesAsync(int campaign, CancellationToken ct) => db.Stages.Where(x => x.CampaignId == campaign).OrderBy(x => x.Sequence).ToListAsync(ct);
    public Task<List<SchoolClass>> ActiveClassesAsync(int campaign, CancellationToken ct) => db.Classes.Where(x => x.CampaignId == campaign && x.IsActive)
        .Include(x => x.School).Include(x => x.Program).Include(x => x.EligibilitySubject)
        .Include(x => x.ScoreFormula).ThenInclude(x => x.Components).ThenInclude(x => x.Subject).ToListAsync(ct);
    public Task<ConfigurationPage<AdmissionCampaign>> ListAsync(ConfigurationQuery query, CancellationToken ct)
    {
        var rows = db.Campaigns.AsNoTracking();
        if (query.Search is not null) rows = rows.Where(x => x.Name.Contains(query.Search));
        if (query.Status.HasValue) rows = rows.Where(x => x.Status == query.Status);
        return ConfigurationPaging.ReadAsync(rows, query, ct);
    }
}
