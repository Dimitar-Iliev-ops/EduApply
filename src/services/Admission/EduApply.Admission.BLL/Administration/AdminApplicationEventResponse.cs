namespace EduApply.Admission.BLL.Administration;

public sealed record AdminApplicationEventResponse(string Status, string ActorId, DateTimeOffset CreatedUtc);
