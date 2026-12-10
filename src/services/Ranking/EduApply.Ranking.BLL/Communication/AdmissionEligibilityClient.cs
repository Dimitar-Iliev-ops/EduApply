using EduApply.ServiceDefaults;
namespace EduApply.Ranking.BLL.Communication;
public sealed class AdmissionEligibilityClient(HttpClient http) : IAdmissionEligibilityClient
{
    public async Task<RankingEligibilityResponse> GetAsync(int campaignId,int stageId,int page=1,int pageSize=20,CancellationToken ct=default)
    {
        if(campaignId<=0||stageId<=0||page<=0||pageSize is <1 or >100) throw new ArgumentOutOfRangeException(nameof(campaignId));
        using var request=new HttpRequestMessage(HttpMethod.Get,FormattableString.Invariant($"internal/v1/ranking-eligibility?campaignId={campaignId}&stageId={stageId}&page={page}&pageSize={pageSize}"));
        return await InternalApiTransport.SendAsync<RankingEligibilityResponse>(http,request,ct);
    }
}
