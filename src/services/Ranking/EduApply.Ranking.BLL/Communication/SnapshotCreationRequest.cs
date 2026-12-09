using System.ComponentModel.DataAnnotations;
namespace EduApply.Ranking.BLL.Communication;
public sealed record SnapshotCreationRequest([property: Range(1, int.MaxValue)] int CampaignId, [property: Range(1, int.MaxValue)] int StageId, [property: Required] string ExpectedVersion);
