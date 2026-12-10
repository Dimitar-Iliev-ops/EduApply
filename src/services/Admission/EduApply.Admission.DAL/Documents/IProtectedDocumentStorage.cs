namespace EduApply.Admission.DAL.Documents;
public interface IProtectedDocumentStorage
{
    Task<Guid> WriteAsync(byte[] content,CancellationToken ct);
    Task<byte[]> ReadAsync(Guid key,CancellationToken ct);
    bool Exists(Guid key);
    IEnumerable<StoredDocumentObject> OlderThan(DateTimeOffset cutoff);
    void Remove(Guid key);
}
