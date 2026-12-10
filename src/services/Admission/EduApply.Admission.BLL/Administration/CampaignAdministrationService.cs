using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Administration;
public sealed class CampaignAdministrationService(CampaignConfigurationStore store, ConfigurationGuard guard, TimeProvider time, Scoring.IScoreCalculationClient scoring) : ICampaignAdministrationService
{
    public async Task<PageResponse<CampaignResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct)
    { guard.Administrator(); return ConfigurationGuard.Page(await store.ListAsync(guard.Query(query,"campaigns"),ct),query,ConfigurationResponses.Campaign); }
    public async Task<CampaignResponse> GetAsync(int id, CancellationToken ct)
    { guard.Administrator(); return ConfigurationResponses.Campaign(ConfigurationGuard.Found(await store.FindAsync(id,ct))); }
    public async Task<CampaignResponse> CreateAsync(CreateCampaignRequest request, CancellationToken ct)
    {
        var value = await guard.WriteAsync("Create", "AdmissionCampaign", request, () =>
        {
            var campaign = new AdmissionCampaign(); Apply(campaign,request); store.Add(campaign); return Task.FromResult(campaign);
        }, x => x.Id, ct);
        return ConfigurationResponses.Campaign(value);
    }
    public async Task<CampaignResponse> UpdateAsync(int id, UpdateCampaignRequest request, CancellationToken ct)
    {
        var value = await guard.WriteAsync("Update", "AdmissionCampaign", request, async () =>
        {
            var campaign = ConfigurationGuard.Found(await store.FindAsync(id,ct)); ConfigurationGuard.Revision(campaign.RowVersion,request.RowVersion);
            ConfigurationGuard.Draft(campaign); Apply(campaign,request); return campaign;
        }, x => x.Id, ct);
        return ConfigurationResponses.Campaign(value);
    }
    public async Task<CampaignResponse> ActivateAsync(int id, ConfigurationRevisionRequest request, CancellationToken ct)
    {
        var value = await guard.WriteAsync("Activate", "AdmissionCampaign", request, async () =>
        {
            var campaign = ConfigurationGuard.Found(await store.FindAsync(id,ct)); ConfigurationGuard.Revision(campaign.RowVersion,request.RowVersion);
            ConfigurationGuard.Draft(campaign);
            var stages = await store.StagesAsync(id,ct); var classes = await store.ActiveClassesAsync(id,ct);
            if (stages.Count == 0 || !stages.Select(x => x.Sequence).SequenceEqual(Enumerable.Range(1,stages.Count)) || classes.Count == 0)
                throw new ApiFailureException(409,"campaign_incomplete","Activation requires contiguous stages from 1 and at least one valid active class.");
            foreach (var stage in stages) StageSchedule.Validate(stage);
            if (time.GetUtcNow() > stages[0].ApplicationsOpenUtc)
                throw new ApiFailureException(409,"campaign_already_started","Activate no later than the first application opening.");
            if (classes.Any(x => !x.School.IsActive || !x.Program.IsActive || !x.ScoreFormula.IsActive
                || x.ScoreFormula.Components.Count == 0 || x.ScoreFormula.Components.Any(c => !c.Subject.IsActive)
                || (x.EligibilitySubjectId.HasValue && x.EligibilitySubject?.IsActive != true)))
                throw new ApiFailureException(409,"inactive_configuration","All active class dependencies must be active and valid.");
            foreach(var formula in classes.Select(x=>x.ScoreFormula).DistinctBy(x=>x.Id))
            {
                var validated=await scoring.ValidateAsync(Scoring.ScoreFormulaMapper.Definition(formula),ct);
                if(!validated.IsValid) throw new ApiFailureException(409,"invalid_campaign_formula",string.Join(" ",validated.Issues.Select(x=>x.Code+": "+x.Message)));
            }
            campaign.Status = CampaignStatus.Active; campaign.ConfigurationLockedUtc = time.GetUtcNow(); return campaign;
        }, x => x.Id, ct);
        return ConfigurationResponses.Campaign(value);
    }
    public async Task<CampaignResponse> ArchiveAsync(int id, ConfigurationRevisionRequest request, CancellationToken ct)
    {
        var value = await guard.WriteAsync("Archive", "AdmissionCampaign", request, async () =>
        {
            var campaign = ConfigurationGuard.Found(await store.FindAsync(id,ct)); ConfigurationGuard.Revision(campaign.RowVersion,request.RowVersion);
            if (campaign.Status == CampaignStatus.Archived) throw new ApiFailureException(409,"already_archived","The campaign is already archived.");
            if (campaign.Status == CampaignStatus.Active && (await store.StagesAsync(id,ct)).Any(x => time.GetUtcNow() < x.PublicationNotBeforeUtc))
                throw new ApiFailureException(409,"campaign_periods_not_finished","Active campaigns can only be archived after all configured publication timing gates.");
            campaign.Status = CampaignStatus.Archived; return campaign;
        }, x => x.Id, ct);
        return ConfigurationResponses.Campaign(value);
    }
    private static void Apply(AdmissionCampaign value, CreateCampaignRequest request)
    { value.Name = ConfigurationGuard.Name(request.Name); value.AcademicYearStart = request.AcademicYearStart; value.AdmissionInformation = request.AdmissionInformation?.Trim() ?? ""; }
}
