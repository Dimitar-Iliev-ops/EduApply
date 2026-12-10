namespace EduApply.Admission.BLL.Candidates;
public sealed record HistoryResponse(string? FromStatus, string ToStatus, string ActorId, DateTimeOffset CreatedUtc, string Reason, long ApplicationRevision);
