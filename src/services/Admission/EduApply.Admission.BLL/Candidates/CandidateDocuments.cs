using System.Security.Cryptography;
using EduApply.Admission.BLL.Administration;
using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Documents;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Candidates;
public sealed class CandidateDocuments(CandidateAccess access,IProtectedDocumentStorage storage,TimeProvider time) : ICandidateDocuments
{
    public async Task<ApplicationResponse> UploadAsync(int applicationId,string rowVersion,string category,string fileName,string contentType,Stream stream,CancellationToken ct)
    {
        var app=await access.OwnedAsync(applicationId,ct); access.Editable(app,rowVersion);
        if(category is not ("EducationCertificate" or "SupportingDocument")) throw new ApiFailureException(400,"invalid_document_category","Use EducationCertificate or SupportingDocument.");
        using var buffer=new MemoryStream(); var block=new byte[81920]; int count;
        while((count=await stream.ReadAsync(block,ct))>0)
        {
            if(buffer.Length+count>DocumentContentPolicy.MaximumBytes) throw new ApiFailureException(400,"invalid_file_size","The maximum document size is 5 MiB.");
            await buffer.WriteAsync(block.AsMemory(0,count),ct);
        }
        var content=buffer.ToArray(); var hash=DocumentContentPolicy.Validate(fileName,contentType,content);
        Guid key;
        try { key=await storage.WriteAsync(content,ct); }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidOperationException)
        { throw new ApiFailureException(503,"document_storage_unavailable","Protected document storage is unavailable."); }
        // On an ambiguous DB/commit failure keep this object for age-delayed reconciliation, never delete a possibly committed document.
        var saved=await access.WriteAsync(async ()=>
        {
            var value=await access.OwnedAsync(applicationId,ct); access.Editable(value,rowVersion);
            if(value.Documents.Count(x=>x.RemovedUtc==null)>=10 || (category=="EducationCertificate"&&value.Documents.Any(x=>x.Category==category&&x.RemovedUtc==null)))
                throw new ApiFailureException(409,"document_limit","Keep at most ten current documents and one current EducationCertificate. Remove the old version while editable before replacing it.");
            value.Documents.Add(new ApplicationDocument { StorageKey=key,Category=category,FileName=fileName,ContentType=contentType.ToLowerInvariant(),Length=content.Length,Sha256=hash,CreatedUtc=time.GetUtcNow() });
            CandidateAccess.Touch(value,time.GetUtcNow()); return value;
        },ct);
        return CandidateResponses.Application(saved);
    }
    public async Task<DocumentContent> GetAsync(int applicationId,Guid documentId,CancellationToken ct)
    {
        var app=await access.OwnedAsync(applicationId,ct); var document=app.Documents.SingleOrDefault(x=>x.Id==documentId&&x.RemovedUtc==null)
            ??throw new ApiFailureException(404,"document_not_found","The document was not found.");
        try
        {
            var content=await storage.ReadAsync(document.StorageKey,ct);
            if(content.Length!=document.Length || !Convert.ToHexString(SHA256.HashData(content)).Equals(document.Sha256,StringComparison.Ordinal)) throw new IOException("Stored content integrity failure.");
            return new(content,document.ContentType,document.FileName);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidOperationException)
        { throw new ApiFailureException(503,"document_storage_unavailable","The stored document is unavailable."); }
    }
    public async Task<ApplicationResponse> RemoveAsync(int applicationId,Guid documentId,ApplicationRevisionRequest request,CancellationToken ct)
    {
        ConfigurationGuard.Validate(request);
        var app=await access.WriteAsync(async ()=>
        {
            var value=await access.OwnedAsync(applicationId,ct); access.Editable(value,request.RowVersion);
            var document=value.Documents.SingleOrDefault(x=>x.Id==documentId&&x.RemovedUtc==null)??throw new ApiFailureException(404,"document_not_found","The document was not found.");
            document.RemovedUtc=time.GetUtcNow(); document.CanPurgeFile=value.SubmissionRevision==0;
            CandidateAccess.Touch(value,time.GetUtcNow()); return value;
        },ct);
        return CandidateResponses.Application(app);
    }
}
