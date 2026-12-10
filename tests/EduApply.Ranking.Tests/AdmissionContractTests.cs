using EduApply.Ranking.BLL.Communication;
using System.Net;
namespace EduApply.Ranking.Tests;
public sealed class AdmissionContractTests
{
    [Fact]
    public async Task SnapshotCommandCarriesStableIdAndIsNotRetriedAfterFailure()
    {
        using var handler = new RecordingHandler(HttpStatusCode.ServiceUnavailable);
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://admission.example/") };
        var id = Guid.NewGuid();
        await Assert.ThrowsAsync<HttpRequestException>(() => new AdmissionInputsClient(http)
            .CreateSnapshotAsync(new(1,2,"revision-7"),id));
        Assert.Equal(1,handler.Calls);
        Assert.Equal(id.ToString("D"),handler.RequestId);
        Assert.Equal("/internal/v1/ranking-inputs",handler.Path);
        Assert.Contains("revision-7",handler.Body);
    }
    [Fact]
    public async Task SnapshotResponseIsTypedAndCancellationStopsNetworkWork()
    {
        using var handler = new RecordingHandler(HttpStatusCode.OK);
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://admission.example/") };
        var client = new AdmissionInputsClient(http);
        Assert.Equal("1",(await client.CreateSnapshotAsync(new(1,2,"rev"),Guid.NewGuid())).Version);
        using var source = new CancellationTokenSource(); source.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetAdmissionDataAsync(Guid.NewGuid(),source.Token));
        Assert.Equal(1,handler.Calls);
    }
}
