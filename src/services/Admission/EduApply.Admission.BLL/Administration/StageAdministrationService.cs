using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Administration;
public sealed class StageAdministrationService(StageConfigurationStore store, CampaignConfigurationStore campaigns,
    ConfigurationGuard guard, StageSchedule schedule) : IStageAdministrationService
{
    public async Task<PageResponse<StageResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct)
    { guard.Administrator(); return ConfigurationGuard.Page(await store.ListAsync(guard.Query(query,"stages"),ct),query,Map); }
    public async Task<StageResponse> GetAsync(int id, CancellationToken ct)
    { guard.Administrator(); return Map(ConfigurationGuard.Found(await store.FindAsync(id,ct))); }
    public async Task<StageResponse> CreateAsync(CreateStageRequest request, CancellationToken ct)
    {
        var value = await guard.WriteAsync("Create","AdmissionStage",request, async () =>
        { var stage = new AdmissionStage(); await ApplyAsync(stage,request,ct); store.Add(stage); return stage; },x => x.Id,ct);
        return Map(value);
    }
    public async Task<StageResponse> UpdateAsync(int id, UpdateStageRequest request, CancellationToken ct)
    {
        var value = await guard.WriteAsync("Update","AdmissionStage",request, async () =>
        {
            var stage = ConfigurationGuard.Found(await store.FindAsync(id,ct)); ConfigurationGuard.Revision(stage.RowVersion,request.RowVersion);
            ConfigurationGuard.Draft(ConfigurationGuard.Found(await campaigns.FindAsync(stage.CampaignId,ct)));
            await ApplyAsync(stage,request,ct); return stage;
        },x => x.Id,ct);
        return Map(value);
    }
    private async Task ApplyAsync(AdmissionStage value, CreateStageRequest request, CancellationToken ct)
    {
        var campaign = ConfigurationGuard.Found(await campaigns.FindAsync(request.CampaignId,ct)); ConfigurationGuard.Draft(campaign);
        value.CampaignId = campaign.Id; value.Campaign = campaign; value.Name = ConfigurationGuard.Name(request.Name); value.Sequence = request.Sequence;
        value.ApplicationsOpenUtc=request.ApplicationsOpenUtc; value.ApplicationsCloseUtc=request.ApplicationsCloseUtc;
        value.ReviewOpenUtc=request.ReviewOpenUtc; value.CorrectionDeadlineUtc=request.CorrectionDeadlineUtc; value.ReviewCloseUtc=request.ReviewCloseUtc;
        value.RankingAvailableUtc=request.RankingAvailableUtc; value.PublicationNotBeforeUtc=request.PublicationNotBeforeUtc;
        StageSchedule.Validate(value);
        if (await store.OverlapsAsync(value,ct)) throw new ApiFailureException(409,"stage_sequence_conflict","Stage sequence is duplicated or its timing overlaps another stage in sequence order.");
    }
    private StageResponse Map(AdmissionStage value) => ConfigurationResponses.Stage(value,schedule,value.Campaign.Status == CampaignStatus.Active);
}
