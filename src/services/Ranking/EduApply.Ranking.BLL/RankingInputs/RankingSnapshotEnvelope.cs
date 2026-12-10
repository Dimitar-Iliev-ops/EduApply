using EduApply.Ranking.BLL.Scoring;
namespace EduApply.Ranking.BLL.RankingInputs;
public sealed record RankingSnapshotEnvelope(Guid SnapshotId, int Version, string Sha256, string PayloadJson);
