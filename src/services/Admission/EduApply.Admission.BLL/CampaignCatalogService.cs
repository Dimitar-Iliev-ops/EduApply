using EduApply.ServiceDefaults;
using EduApply.Admission.DAL;
namespace EduApply.Admission.BLL;
public sealed class CampaignCatalogService(DemoCatalogReader reader) : ICampaignCatalogService
{
    public async Task<PageResponse<CampaignSummary>> ListPageAsync(PageRequest page, CancellationToken cancellationToken = default)
    {
        System.ComponentModel.DataAnnotations.Validator.ValidateObject(page, new(page), true);
        var items = await ListAsync(cancellationToken);
        var offset = ((long)page.Page - 1) * page.PageSize;
        var selected = offset >= items.Count ? Array.Empty<CampaignSummary>() : items.Skip((int)offset).Take(page.PageSize).ToArray();
        return new(selected, page.Page, page.PageSize, items.Count);
    }
    public async Task<IReadOnlyList<CampaignSummary>> ListAsync(CancellationToken cancellationToken = default) =>
        (await reader.ListAsync(cancellationToken)).Select(x => new CampaignSummary(x.Id, x.Name, x.SchoolYear, true,
            x.Programs.Select(p => new ProgramSummary(p.Name, p.Capacity)).ToArray())).ToArray();
}
