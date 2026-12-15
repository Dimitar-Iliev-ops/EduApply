using EduApply.ServiceDefaults;

namespace EduApply.Admission.BLL.Administration;

public interface IAdminAdmissionReports
{
    Task<AdminAdmissionTotalsResponse> DashboardAsync(CancellationToken ct);
    Task<PageResponse<AdminApplicationResponse>> ApplicationsAsync(AdminReportQuery query, CancellationToken ct);
    Task<AdminApplicationDetailResponse> ApplicationAsync(int id, CancellationToken ct);
    Task<PageResponse<AdminAuditResponse>> AuditAsync(AdminReportQuery query, CancellationToken ct);
}
