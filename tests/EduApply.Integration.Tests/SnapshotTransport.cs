using System.Net;
using System.Net.Http.Json;
using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Integration.Tests;
public sealed class SnapshotTransport(AuthenticationFixture fixture,HttpMessageHandler inner) : DelegatingHandler(inner)
{
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
 {
  if(fixture.SnapshotFault=="Unavailable") return new(HttpStatusCode.ServiceUnavailable);
  if(fixture.SnapshotFault=="Pause") {fixture.SnapshotEntered.TrySetResult();await fixture.ReleaseSnapshot.Task.WaitAsync(ct);}
  var response=await base.SendAsync(request,ct);
  if(fixture.SnapshotFault=="BadHash"&&response.IsSuccessStatusCode) {
   var data=(await response.Content.ReadFromJsonAsync<RankingSnapshotEnvelope>(ct))!;response.Content=JsonContent.Create(data with {Sha256=new string('0',64)});
  }
  return response;
 }
}
