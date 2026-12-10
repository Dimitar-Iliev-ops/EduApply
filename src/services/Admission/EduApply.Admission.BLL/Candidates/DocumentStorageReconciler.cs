using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Documents;
namespace EduApply.Admission.BLL.Candidates;
public sealed class DocumentStorageReconciler(IProtectedDocumentStorage storage,CandidateApplicationStore store,TimeProvider time)
{
    public async Task<int> SweepAsync(CancellationToken ct)
    {
        var cutoff=time.GetUtcNow().AddHours(-24); var removed=0;
        foreach(var item in storage.OlderThan(cutoff))
        {
            ct.ThrowIfCancellationRequested();
            if(!await store.RetainFileAsync(item.Key,cutoff,ct)) { storage.Remove(item.Key); removed++; }
        }
        return removed;
    }
}
