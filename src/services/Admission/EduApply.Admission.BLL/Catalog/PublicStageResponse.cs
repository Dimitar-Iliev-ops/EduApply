using EduApply.Admission.BLL.Administration;
namespace EduApply.Admission.BLL.Catalog;
public sealed record PublicStageResponse(int Id, string Name, int Sequence, DateTimeOffset ApplicationsOpenUtc, DateTimeOffset ApplicationsCloseUtc, DateTimeOffset ReviewOpenUtc, DateTimeOffset CorrectionDeadlineUtc, DateTimeOffset ReviewCloseUtc, DateTimeOffset RankingAvailableUtc, DateTimeOffset PublicationNotBeforeUtc, StageWindowResponse Window);
