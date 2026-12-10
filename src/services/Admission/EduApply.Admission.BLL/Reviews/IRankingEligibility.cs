namespace EduApply.Admission.BLL.Reviews;
public interface IRankingEligibility
{
    Task<RankingEligibilityResponse> GetAsync(RankingEligibilityRequest request,CancellationToken ct);
}
