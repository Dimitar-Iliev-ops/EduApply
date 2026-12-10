using EduApply.Ranking.BLL.Scoring;
using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Ranking.BLL.Management;
public sealed record RankingDetailsResponse(RankingRunResponse Run,Guid? SourceSnapshotId,string? SourceHash,RankingInput? PreservedInput,IReadOnlyList<ExecutionLogResponse> ExecutionLog);
