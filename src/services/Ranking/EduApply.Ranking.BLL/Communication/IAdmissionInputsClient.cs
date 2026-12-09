namespace EduApply.Ranking.BLL.Communication;
public interface IAdmissionInputsClient
{
    Task<SnapshotDescriptor> CreateSnapshotAsync(SnapshotCreationRequest request, Guid requestId, CancellationToken cancellationToken = default);
    Task<AdmissionDataResponse> GetAdmissionDataAsync(Guid snapshotId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FormulaConfigurationResponse>> GetFormulasAsync(Guid snapshotId, CancellationToken cancellationToken = default);
}
