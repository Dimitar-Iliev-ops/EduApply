using EduApply.Ranking.BLL.Scoring;
using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Ranking.BLL.Management;
public sealed record RankingStatisticsResponse(int EligibleCandidateCount,int AvailablePlaces,int AssignedCount,int UnassignedCount,
 IReadOnlyList<RankingClassResponse> Classes,IReadOnlyList<PreferenceAssignmentCount> PreferenceDistribution);
