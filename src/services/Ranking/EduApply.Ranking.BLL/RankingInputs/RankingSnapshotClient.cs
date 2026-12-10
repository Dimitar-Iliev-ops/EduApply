using System.Net.Http.Json;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Ranking.BLL.RankingInputs;
public sealed class RankingSnapshotClient(HttpClient http) : IRankingSnapshotClient
{
 public async Task<RankingSnapshotEnvelope> CreateAsync(RankingRequest request,CancellationToken ct)
 {
  if(request.RequestId==Guid.Empty) throw new ArgumentException("A stable snapshot request ID is required.",nameof(request));
  try {
   using var message=new HttpRequestMessage(HttpMethod.Post,"internal/v1/ranking-inputs") {Content=JsonContent.Create(request)};
   message.Headers.Add("Idempotency-Key",request.RequestId.ToString("D"));
   using var response=await http.SendAsync(message,ct);
   if(response.StatusCode is System.Net.HttpStatusCode.Conflict or System.Net.HttpStatusCode.BadRequest)
    throw new ApiFailureException((int)response.StatusCode,"ranking_source_not_ready","Admission rejected the source snapshot. Check stage timing, tie subjects and approved evidence.");
   response.EnsureSuccessStatusCode();
   return await response.Content.ReadFromJsonAsync<RankingSnapshotEnvelope>(ct)??throw new System.Text.Json.JsonException();
  }
  catch(HttpRequestException) {throw new ApiFailureException(503,"ranking_source_unavailable","Admission snapshot service is unavailable. No live-page fallback is used.");}
  catch(OperationCanceledException) when(!ct.IsCancellationRequested) {throw new ApiFailureException(503,"ranking_source_unavailable","Admission snapshot request timed out.");}
  catch(System.Text.Json.JsonException) {throw new ApiFailureException(502,"ranking_source_invalid","Admission returned an invalid snapshot envelope.");}
 }
}
