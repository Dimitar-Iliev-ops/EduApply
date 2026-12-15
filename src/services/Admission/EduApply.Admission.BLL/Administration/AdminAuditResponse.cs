namespace EduApply.Admission.BLL.Administration;

public sealed record AdminAuditResponse(long Id, string ActorId, string Operation, string ResourceType,
    string ResourceId, DateTimeOffset CreatedUtc, IReadOnlyList<string> FieldsProvided);
