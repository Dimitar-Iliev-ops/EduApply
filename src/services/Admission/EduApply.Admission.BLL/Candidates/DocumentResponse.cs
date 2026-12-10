namespace EduApply.Admission.BLL.Candidates;
public sealed record DocumentResponse(Guid Id, string Category, string FileName, string ContentType, long Length, string Sha256, DateTimeOffset CreatedUtc);
