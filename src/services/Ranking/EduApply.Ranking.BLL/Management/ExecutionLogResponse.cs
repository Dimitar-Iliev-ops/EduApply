using EduApply.Ranking.BLL.Scoring;
using EduApply.Ranking.BLL.RankingInputs;
namespace EduApply.Ranking.BLL.Management;
public sealed record ExecutionLogResponse(DateTimeOffset CreatedUtc,string Event,string ActorId,string DetailsJson);
