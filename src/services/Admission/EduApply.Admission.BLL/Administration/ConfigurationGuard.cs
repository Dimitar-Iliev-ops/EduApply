using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.RegularExpressions;
using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
using Microsoft.AspNetCore.Http;
namespace EduApply.Admission.BLL.Administration;
public sealed class ConfigurationGuard(ConfigurationUnitOfWork unit, IRequestActor actor, TimeProvider time, IHttpContextAccessor http)
{
    public void Administrator() => actor.RequireRole("Administrator");
    public static void Validate(object request)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(request, new ValidationContext(request), errors, true))
            throw new ApiFailureException(400, "invalid_configuration", string.Join(" ", errors.Select(x => x.ErrorMessage)));
    }
    public static string Name(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ApiFailureException(400, "invalid_name", "A nonblank name is required.");
        return value.Trim();
    }
    public static string Code(string value)
    {
        var code = value.Trim().ToUpperInvariant();
        if (!Regex.IsMatch(code, "^[A-Z0-9][A-Z0-9._-]{0,31}$", RegexOptions.CultureInvariant))
            throw new ApiFailureException(400, "invalid_code", "Use a code of 1–32 ASCII letters/digits, dot, underscore or hyphen.");
        return code;
    }
    public static void Decimal(decimal value)
    {
        if (decimal.Round(value, 4) != value) throw new ApiFailureException(400, "invalid_precision", "Use at most four decimal places.");
    }
    public static T Found<T>(T? value) where T:class => value ?? throw new ApiFailureException(404, "configuration_not_found", "The configuration resource was not found.");
    public static void Revision(byte[] actual, string expected)
    {
        byte[] parsed;
        try { parsed = Convert.FromBase64String(expected); }
        catch (FormatException) { throw new ApiFailureException(400, "invalid_revision", "A valid rowVersion is required."); }
        if (parsed.Length != 8) throw new ApiFailureException(400, "invalid_revision", "A valid rowVersion is required.");
        if (!actual.SequenceEqual(parsed)) throw new ApiFailureException(409, "stale_configuration", "Configuration changed. Reload before editing.");
    }
    public static void Draft(AdmissionCampaign campaign)
    {
        if (campaign.Status != CampaignStatus.Draft || campaign.ConfigurationLockedUtc.HasValue)
            throw new ApiFailureException(409, "configuration_locked", "Campaign configuration is immutable after activation/archive. Create a new campaign instead.");
    }
    public ConfigurationQuery Query(ConfigurationListRequest request, string resource)
    {
        Validate(request);
        var sorts = resource == "stages" ? new[] { "id", "name", "sequence" } : resource is "campaigns" or "formulas" ? new[] { "id", "name" } : new[] { "id", "name", "code" };
        if (!sorts.Contains(request.SortBy) || (request.CampaignId.HasValue && resource is not ("stages" or "classes"))
            || (request.SchoolId.HasValue && resource is not ("programs" or "classes"))
            || (request.Active.HasValue && resource is "campaigns" or "stages")
            || (request.Status is not null && resource != "campaigns") || (request.DefinitionId.HasValue && resource != "formulas"))
            throw new ApiFailureException(400, "invalid_filter", "Unsupported filter or sort field for this resource.");
        CampaignStatus? status = request.Status switch { null => null, "Draft" => CampaignStatus.Draft, "Active" => CampaignStatus.Active, "Archived" => CampaignStatus.Archived,
            _ => throw new ApiFailureException(400, "invalid_filter", "Unknown campaign status.") };
        return new(request.Page, request.PageSize, string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim(), request.SortBy,
            request.Descending, request.Active, request.CampaignId, request.SchoolId, status, request.DefinitionId);
    }
    public async Task<T> WriteAsync<T>(string operation, string resource, object request, Func<Task<T>> action, Func<T,int> id, CancellationToken ct)
    {
        Administrator(); Validate(request);
        try
        {
            return await unit.WriteAsync(action, value => new AuditLog
            {
                ActorId = actor.SubjectId, Operation = operation, ResourceType = resource, ResourceId = id(value).ToString(System.Globalization.CultureInfo.InvariantCulture),
                CreatedUtc = time.GetUtcNow(), CorrelationId = http.HttpContext?.TraceIdentifier ?? "background",
                ChangeInformation = JsonSerializer.Serialize(new { fieldsProvided = request.GetType().GetProperties().Where(x => x.Name != "RowVersion").Select(x => x.Name).Order().ToArray() })
            }, ct);
        }
        catch (ConfigurationConflictException) { throw new ApiFailureException(409, "configuration_conflict", "Configuration changed or conflicts with an existing code, sequence or retained reference."); }
    }
    public static PageResponse<TResponse> Page<TEntity,TResponse>(ConfigurationPage<TEntity> value, ConfigurationListRequest query, Func<TEntity,TResponse> map) =>
        new(value.Items.Select(map).ToArray(), query.Page, query.PageSize, value.Total);
}
