using EduApply.Admission.DAL.Configuration;
namespace EduApply.Admission.DAL.Applications;
public sealed class ApplicationPreference
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public Application Application { get; set; } = null!;
    public int CampaignId { get; set; }
    public int ClassId { get; set; }
    public SchoolClass Class { get; set; } = null!;
    public int Position { get; set; }
}
