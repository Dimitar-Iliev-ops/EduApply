namespace EduApply.Ranking.BLL.RankingInputs;
public interface IRankingSnapshotClient
{
 Task<RankingSnapshotEnvelope> CreateAsync(RankingRequest request,CancellationToken ct);
}
