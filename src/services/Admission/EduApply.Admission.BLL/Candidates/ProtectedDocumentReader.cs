using System.Security.Cryptography;
using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Documents;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Candidates;
public sealed class ProtectedDocumentReader(IProtectedDocumentStorage storage)
{
    public async Task<DocumentContent> ReadAsync(ApplicationDocument document,CancellationToken ct)
    {
        try
        {
            var content=await storage.ReadAsync(document.StorageKey,ct);
            if(content.Length!=document.Length||!Convert.ToHexString(SHA256.HashData(content)).Equals(document.Sha256,StringComparison.Ordinal)) throw new IOException("Stored content integrity failure.");
            return new(content,document.ContentType,document.FileName);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidOperationException)
        { throw new ApiFailureException(503,"document_storage_unavailable","The stored document is unavailable."); }
    }
}
