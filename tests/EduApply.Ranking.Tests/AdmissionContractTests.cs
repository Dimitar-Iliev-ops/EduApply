using EduApply.Ranking.BLL.RankingInputs;
using EduApply.ServiceDefaults.Security;
using System.Net;
namespace EduApply.Ranking.Tests;
public sealed class AdmissionContractTests
{
 [Fact] public async Task SnapshotCommandCarriesStableIdAndIsNotRetriedAfterFailure()
 {
  using var handler=new RecordingHandler(HttpStatusCode.ServiceUnavailable);using var http=new HttpClient(handler) {BaseAddress=new Uri("https://admission.example/")};var id=Guid.NewGuid();
  var error=await Assert.ThrowsAsync<ApiFailureException>(()=>new RankingSnapshotClient(http).CreateAsync(new() {CampaignId=1,StageId=2,RequestId=id},CancellationToken.None));
  Assert.Equal(503,error.Status);Assert.Equal(1,handler.Calls);Assert.Equal(id.ToString("D"),handler.RequestId);Assert.Equal("/internal/v1/ranking-inputs",handler.Path);Assert.Contains(id.ToString("D"),handler.Body);
 }
 [Fact] public async Task SnapshotResponseIsTypedAndCancellationStopsNetworkWork()
 {
  using var handler=new RecordingHandler(HttpStatusCode.OK);using var http=new HttpClient(handler) {BaseAddress=new Uri("https://admission.example/")};var client=new RankingSnapshotClient(http);
  Assert.Equal(1,(await client.CreateAsync(new() {CampaignId=1,StageId=2,RequestId=Guid.NewGuid()},CancellationToken.None)).Version);
  using var source=new CancellationTokenSource();source.Cancel();await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>client.CreateAsync(new() {RequestId=Guid.NewGuid()},source.Token));Assert.Equal(1,handler.Calls);
 }
}
