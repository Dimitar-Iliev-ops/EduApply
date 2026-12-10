namespace EduApply.Admission.BLL.RankingInputs;
public interface IRankingSourceSnapshots
{
 Task<RankingSnapshotEnvelope> CreateAsync(RankingRequest request,CancellationToken ct);
 Task<RankingSnapshotEnvelope> GetAsync(Guid id,CancellationToken ct);
}
