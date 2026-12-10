namespace EduApply.Admission.DAL;
public sealed record DemoCampaign(string Id, string Name, string SchoolYear, IReadOnlyList<DemoProgram> Programs);
