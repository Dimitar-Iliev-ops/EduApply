namespace EduApply.Admission.DAL.Configuration;

public sealed class AdmissionStage
{
    public int Id { get; set; }
    public int CampaignId { get; set; }
    public AdmissionCampaign Campaign { get; set; } = null!;
    public string Name { get; set; } = "";
    public int Sequence { get; set; }
    public DateTimeOffset ApplicationsOpenUtc { get; set; }
    public DateTimeOffset ApplicationsCloseUtc { get; set; }
    public DateTimeOffset ReviewOpenUtc { get; set; }
    public DateTimeOffset CorrectionDeadlineUtc { get; set; }
    public DateTimeOffset ReviewCloseUtc { get; set; }
    public DateTimeOffset RankingAvailableUtc { get; set; }
    public DateTimeOffset PublicationNotBeforeUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
