namespace EduApply.Admission.BLL;
public sealed record CampaignSummary(string Id, string Name, string SchoolYear, bool IsDemo, IReadOnlyList<ProgramSummary> Programs);
