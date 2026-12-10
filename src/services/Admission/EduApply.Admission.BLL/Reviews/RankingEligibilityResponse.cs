namespace EduApply.Admission.BLL.Reviews;
public sealed record RankingEligibilityResponse(int CampaignId,int StageId,DateTimeOffset ObservedUtc,int Page,int PageSize,long TotalCount,IReadOnlyList<EligibleApplicationResponse> Items)
{
    public bool IsSnapshot => false;
}
