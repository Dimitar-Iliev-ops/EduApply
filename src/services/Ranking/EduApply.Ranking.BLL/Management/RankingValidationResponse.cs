using EduApply.Ranking.BLL.Scoring;
using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Ranking.BLL.Management;
public sealed record RankingValidationResponse(bool IsReady,Guid? SourceSnapshotId,string? SourceHash,int EligibleCandidateCount,int AvailablePlaces,int EligiblePreferenceCount,IReadOnlyList<string> Issues);
