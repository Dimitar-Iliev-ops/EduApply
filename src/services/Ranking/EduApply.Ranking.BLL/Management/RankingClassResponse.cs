using EduApply.Ranking.BLL.Scoring;
using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Ranking.BLL.Management;
public sealed record RankingClassResponse(int ClassId,string Name,int AvailableCapacity,int AssignedCount,int RemainingPlaces,decimal? MinimumEligibleScore,decimal? MaximumEligibleScore,RankingClassInput Input);
