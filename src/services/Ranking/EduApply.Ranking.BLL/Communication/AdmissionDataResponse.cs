using System.ComponentModel.DataAnnotations;
namespace EduApply.Ranking.BLL.Communication;
public sealed record AdmissionDataResponse(Guid SnapshotId, string Version, IReadOnlyList<ApprovedApplicationInput> Applications);
