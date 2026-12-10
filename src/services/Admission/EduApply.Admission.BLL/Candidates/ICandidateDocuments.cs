namespace EduApply.Admission.BLL.Candidates;
public interface ICandidateDocuments
{
    Task<ApplicationResponse> UploadAsync(int applicationId,string rowVersion,string category,string fileName,string contentType,Stream stream,CancellationToken ct);
    Task<DocumentContent> GetAsync(int applicationId,Guid documentId,CancellationToken ct);
    Task<ApplicationResponse> RemoveAsync(int applicationId,Guid documentId,ApplicationRevisionRequest request,CancellationToken ct);
}
