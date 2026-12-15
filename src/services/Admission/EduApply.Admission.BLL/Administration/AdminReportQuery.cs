namespace EduApply.Admission.BLL.Administration;

public sealed class AdminReportQuery
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public int[] ApplicationIds { get; init; } = [];
    public int? CampaignId { get; init; }
    public int? StageId { get; init; }
    public string? Status { get; init; }
    public string? Search { get; init; }
    public string? Operation { get; init; }
    public bool AdministrativeOnly { get; init; }
    public bool Descending { get; init; } = true;
}
