using EduApply.Admission.BLL.Scoring;
namespace EduApply.Admission.BLL.RankingInputs;
public sealed record RankingSnapshotEnvelope(Guid SnapshotId, int Version, string Sha256, string PayloadJson);
