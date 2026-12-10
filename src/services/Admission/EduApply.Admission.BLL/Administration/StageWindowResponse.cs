namespace EduApply.Admission.BLL.Administration;
public sealed record StageWindowResponse(string State, bool CanSubmit, bool CanCorrect, bool CanReview, bool CanRank, bool PublicationTimeReached);
