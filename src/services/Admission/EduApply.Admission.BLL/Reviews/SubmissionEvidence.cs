using System.Text.Json;
using EduApply.Admission.BLL.Candidates;
using EduApply.Admission.DAL.Applications;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Reviews;
public sealed class SubmissionEvidence(CandidateApplicationStore store,ApplicationCompleteness completeness,ProtectedDocumentReader reader)
{
    public static SubmissionResponse Read(Application app,int? revision=null)
    {
        var snapshot=app.Submissions.SingleOrDefault(x=>x.Revision==(revision??app.SubmissionRevision))??throw new ApiFailureException(404,"submission_not_found","The submitted revision was not found.");
        try {return new(snapshot.Revision,snapshot.CreatedUtc,JsonSerializer.Deserialize<SubmissionPayload>(snapshot.PayloadJson)??throw new JsonException());}
        catch(JsonException) {throw new ApiFailureException(409,"submission_inconsistent","The submitted evidence is inconsistent.");}
    }
    public async Task<IReadOnlyList<ValidationIssueResponse>> ValidateAsync(Application app,SubmissionPayload payload,CancellationToken ct)
    {
        var classes=await store.ClassesAsync(payload.Preferences.Select(x=>x.ClassId).ToArray(),ct);
        var subjects=await store.SubjectsAsync(payload.ExamResults.Select(x=>x.SubjectId).ToArray(),ct);
        return completeness.InspectSubmission(payload,classes,subjects,app.Documents.ToArray(),app.CampaignId);
    }
    public async Task<(IReadOnlyList<ApplicationScorePreviewInput> Scores, IReadOnlyList<ReviewClassResponse> Classes)> PreviewInputsAsync(Application app,SubmissionPayload payload,CancellationToken ct)
    {
        var classes=await store.ClassesAsync(payload.Preferences.Select(x=>x.ClassId).ToArray(),ct);
        var scores = payload.Preferences.OrderBy(x=>x.Position).Select(p=>ScorePreviewInputFactory.Create(app.Id,app.Revision,p.ClassId,
            classes.Single(x=>x.Id==p.ClassId).ScoreFormula,payload.ExamResults)).ToArray();
        return (scores, classes.Select(item => new ReviewClassResponse(item.Id, item.School.Name, item.Program.Name)).ToArray());
    }
    public async Task<DocumentContent> DocumentAsync(Application app,Guid id,int? revision,CancellationToken ct)
    {
        var payload=Read(app,revision).Payload;var frozen=payload.Documents.SingleOrDefault(x=>x.Id==id);
        var document=app.Documents.SingleOrDefault(x=>x.Id==id);
        if(frozen is null||document is null) throw new ApiFailureException(404,"submitted_document_not_found","The document is not part of this submitted revision.");
        if(frozen.Sha256!=document.Sha256||frozen.Length!=document.Length||frozen.ContentType!=document.ContentType) throw new ApiFailureException(409,"submission_inconsistent","Submitted document metadata changed.");
        return await reader.ReadAsync(document,ct);
    }
}
