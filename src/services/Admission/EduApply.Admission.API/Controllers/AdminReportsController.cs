using EduApply.Admission.BLL.Administration;
using EduApply.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduApply.Admission.API.Controllers;

[ApiController, Authorize(Policy = "Administrator"), Route("api/admin/reports")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminReportsController(IAdminAdmissionReports reports) : ControllerBase
{
    [HttpGet("dashboard")]
    public Task<AdminAdmissionTotalsResponse> Dashboard(CancellationToken ct) => reports.DashboardAsync(ct);

    [HttpGet("applications")]
    public Task<PageResponse<AdminApplicationResponse>> Applications([FromQuery] AdminReportQuery query, CancellationToken ct)
        => reports.ApplicationsAsync(query, ct);

    [HttpGet("applications/{id:int}")]
    public Task<AdminApplicationDetailResponse> Application(int id, CancellationToken ct) => reports.ApplicationAsync(id, ct);

    [HttpGet("audit")]
    public Task<PageResponse<AdminAuditResponse>> Audit([FromQuery] AdminReportQuery query, CancellationToken ct)
        => reports.AuditAsync(query, ct);
}
