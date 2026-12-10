using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Administration;

public class CreateStageRequest
{
    [Range(1,int.MaxValue)] public int CampaignId { get; init; }
    [Required, StringLength(150)] public string Name { get; init; } = "";
    [Range(1,100)] public int Sequence { get; init; }
    public DateTimeOffset ApplicationsOpenUtc { get; init; }
    public DateTimeOffset ApplicationsCloseUtc { get; init; }
    public DateTimeOffset ReviewOpenUtc { get; init; }
    public DateTimeOffset CorrectionDeadlineUtc { get; init; }
    public DateTimeOffset ReviewCloseUtc { get; init; }
    public DateTimeOffset RankingAvailableUtc { get; init; }
    public DateTimeOffset PublicationNotBeforeUtc { get; init; }
}
