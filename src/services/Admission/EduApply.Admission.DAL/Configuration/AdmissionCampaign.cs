namespace EduApply.Admission.DAL.Configuration;

public sealed class AdmissionCampaign
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int AcademicYearStart { get; set; }
    public string AdmissionInformation { get; set; } = "";
    public CampaignStatus Status { get; set; } = CampaignStatus.Draft;
    public DateTimeOffset? ConfigurationLockedUtc { get; set; }
    public ICollection<AdmissionStage> Stages { get; set; } = new List<AdmissionStage>();
    public byte[] RowVersion { get; set; } = [];
}
