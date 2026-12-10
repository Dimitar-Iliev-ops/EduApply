namespace EduApply.Admission.DAL.Configuration;
public sealed record ConfigurationQuery(int Page, int PageSize, string? Search, string SortBy, bool Descending,
    bool? Active = null, int? CampaignId = null, int? SchoolId = null, CampaignStatus? Status = null, Guid? DefinitionId = null);
