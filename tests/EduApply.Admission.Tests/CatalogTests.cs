using EduApply.Admission.BLL;
using EduApply.Admission.DAL;
using EduApply.ServiceDefaults;
namespace EduApply.Admission.Tests;
public sealed class CatalogTests
{
    private readonly CampaignCatalogService catalog = new(new DemoCatalogReader());
    [Fact]
    public async Task ExtremePageDoesNotOverflowOrReturnDemoRows()
    {
        var page = await catalog.ListPageAsync(new PageRequest { Page = int.MaxValue, PageSize = 100 });
        Assert.Empty(page.Items);
        Assert.Equal(1, page.TotalCount);
    }
    [Fact]
    public async Task CancellationIsNotIgnoredByTheDemoRead()
    {
        using var source = new CancellationTokenSource(); source.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => catalog.ListAsync(source.Token));
    }
    [Theory]
    [InlineData(0,20)] [InlineData(1,101)]
    public async Task InvalidPaginationIsRejectedInBusinessLayer(int number, int size) =>
        await Assert.ThrowsAsync<System.ComponentModel.DataAnnotations.ValidationException>(() =>
            catalog.ListPageAsync(new PageRequest { Page = number, PageSize = size }));
}
