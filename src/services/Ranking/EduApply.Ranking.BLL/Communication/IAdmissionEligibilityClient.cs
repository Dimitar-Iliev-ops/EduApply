namespace EduApply.Ranking.BLL.Communication;
public interface IAdmissionEligibilityClient
{
    Task<RankingEligibilityResponse> GetAsync(int campaignId,int stageId,int page=1,int pageSize=20,CancellationToken ct=default);
}
