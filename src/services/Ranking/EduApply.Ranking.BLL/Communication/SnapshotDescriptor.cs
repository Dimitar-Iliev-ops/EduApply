using System.ComponentModel.DataAnnotations;
namespace EduApply.Ranking.BLL.Communication;
public sealed record SnapshotDescriptor(Guid SnapshotId, string Version, string ContentHash, DateTimeOffset CreatedUtc);
