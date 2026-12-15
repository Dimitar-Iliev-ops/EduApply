using System.Text.Json;
using EduApply.Admission.BLL.Reviews;
using EduApply.Admission.DAL.Administration;
using EduApply.Admission.DAL.Applications;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;

namespace EduApply.Admission.BLL.Administration;

public sealed class AdminAdmissionReports(AdminAdmissionReadStore store, IRequestActor actor, TimeProvider time) : IAdminAdmissionReports
{
    public async Task<AdminAdmissionTotalsResponse> DashboardAsync(CancellationToken ct)
    {
        actor.RequireRole("Administrator");
        var now = time.GetUtcNow();
        var data = await store.TotalsAsync(new DateTimeOffset(now.UtcDateTime.Date.AddDays(-29), TimeSpan.Zero), ct);
        return new(data.Candidates, data.Applications, data.Approved, data.Pending, data.Returned, data.Drafts,
            data.ActiveCampaigns, data.AvailablePlaces,
            data.Submissions.Select(item => new AdminSubmissionCountResponse(item.Date, item.Count)).ToArray(),
            data.Campaigns.Select(item => new AdminCampaignCountResponse(item.Id, item.StageCount, item.ApplicationCount)).ToArray());
    }

    public async Task<PageResponse<AdminApplicationResponse>> ApplicationsAsync(AdminReportQuery query, CancellationToken ct)
    {
        actor.RequireRole("Administrator");
        Validate(query);
        ApplicationStatus? status = null;
        if (query.Status is not null)
        {
            if (!Enum.TryParse<ApplicationStatus>(query.Status, out var value) || value.ToString() != query.Status)
                throw InvalidFilter();
            status = value;
        }
        var (items, total) = await store.ApplicationsAsync(query.Page, query.PageSize, query.CampaignId, query.StageId, status,
            Search(query.Search), query.Descending, query.ApplicationIds, ct);
        return new(items.Select(Map).ToArray(), query.Page, query.PageSize, total);
    }

    public async Task<AdminApplicationDetailResponse> ApplicationAsync(int id, CancellationToken ct)
    {
        actor.RequireRole("Administrator");
        var app = await store.ApplicationAsync(id, ct) ?? throw new ApiFailureException(404, "application_not_found", "Application not found.");
        var snapshot = app.SubmissionRevision > 0 ? SubmissionEvidence.Read(app) : null;
        var name = app.Submissions.FirstOrDefault(item => item.Revision == app.SubmissionRevision)?.CandidateName;
        return new(new(app.Id, app.RegistrationNumber, app.CampaignId, app.Campaign.Name, app.StageId, app.Stage.Name,
            name, app.Status.ToString(), app.SubmittedUtc, app.SubmissionRevision),
            snapshot?.Payload.Preferences ?? [], snapshot?.Payload.Documents.Select(item => item.Category).ToArray() ?? [],
            app.History.OrderBy(item => item.CreatedUtc).ThenBy(item => item.Id)
                .Select(item => new AdminApplicationEventResponse(item.ToStatus.ToString(), item.ActorId, item.CreatedUtc)).ToArray());
    }

    public async Task<PageResponse<AdminAuditResponse>> AuditAsync(AdminReportQuery query, CancellationToken ct)
    {
        actor.RequireRole("Administrator");
        Validate(query);
        var (items, total) = await store.AuditAsync(query.Page, query.PageSize, Search(query.Operation), Search(query.Search), query.Descending, query.AdministrativeOnly, ct);
        return new(items.Select(item => new AdminAuditResponse(item.Id, item.ActorId, item.Operation, item.ResourceType, item.ResourceId,
            item.CreatedUtc, FieldNames(item.ChangeInformation))).ToArray(), query.Page, query.PageSize, total);
    }

    private static string[] FieldNames(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("fieldsProvided", out var fields) && fields.ValueKind == JsonValueKind.Array)
                return fields.EnumerateArray().Where(field => field.ValueKind == JsonValueKind.String)
                    .Select(field => field.GetString()!).Where(name => name.Length <= 64 && name.All(char.IsAsciiLetterOrDigit)).ToArray();
        }
        catch (JsonException)
        {
            // Historical non-structured values do not belong in the staff log.
        }
        return [];
    }

    private static AdminApplicationResponse Map(AdminApplicationRow row) => new(row.Id, row.RegistrationNumber,
        row.CampaignId, row.CampaignName, row.StageId, row.StageName, row.CandidateName, row.Status.ToString(), row.SubmittedUtc, row.SubmissionRevision);

    private static string? Search(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static ApiFailureException InvalidFilter() => new(400, "invalid_report_filter", "Use valid report filters and pagination.");

    private static void Validate(AdminReportQuery query)
    {
        if (query.Page < 1 || query.PageSize is < 1 or > 100 || query.CampaignId is <= 0 ||
            query.StageId is <= 0 || query.Search?.Length > 150 || query.Operation?.Length > 100 ||
            query.ApplicationIds.Length > 100 || query.ApplicationIds.Any(id => id <= 0))
            throw InvalidFilter();
    }
}
