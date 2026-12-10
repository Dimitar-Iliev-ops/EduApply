using EduApply.Admission.DAL.Configuration;
using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL.Applications;
public sealed class CandidateApplicationStore(AdmissionDbContext db)
{
    public Task<CandidateAdmissionProfile?> ProfileAsync(string subject,CancellationToken ct) => db.CandidateProfiles.SingleOrDefaultAsync(x=>x.IdentitySubjectId==subject,ct);
    public Task<Application?> OwnedAsync(int id,string subject,CancellationToken ct) => Graph().SingleOrDefaultAsync(x=>x.Id==id && x.CandidateProfile.IdentitySubjectId==subject,ct);
    private IQueryable<Application> Graph() => db.Applications.AsSplitQuery().Include(x=>x.CandidateProfile).Include(x=>x.Campaign).Include(x=>x.Stage)
        .Include(x=>x.ExamResults).ThenInclude(x=>x.Subject).Include(x=>x.Preferences).ThenInclude(x=>x.Class).ThenInclude(x=>x.ScoreFormula).ThenInclude(x=>x.Components).ThenInclude(x=>x.Subject)
        .Include(x=>x.Preferences).ThenInclude(x=>x.Class).ThenInclude(x=>x.EligibilitySubject)
        .Include(x=>x.Preferences).ThenInclude(x=>x.Class).ThenInclude(x=>x.School)
        .Include(x=>x.Preferences).ThenInclude(x=>x.Class).ThenInclude(x=>x.Program)
        .Include(x=>x.Documents).Include(x=>x.History).Include(x=>x.Submissions).Include(x=>x.Reviews);
    public Task<List<Application>> MineAsync(string subject,int page,int size,CancellationToken ct) => db.Applications.AsNoTracking().Where(x=>x.CandidateProfile.IdentitySubjectId==subject)
        .OrderByDescending(x=>x.Id).Skip((int)Math.Min(int.MaxValue,((long)page-1)*size)).Take(size).ToListAsync(ct);
    public Task<long> CountAsync(string subject,CancellationToken ct) => db.Applications.LongCountAsync(x=>x.CandidateProfile.IdentitySubjectId==subject,ct);
    public Task<bool> ExistsAsync(int profile,int campaign,CancellationToken ct) => db.Applications.AnyAsync(x=>x.CandidateProfileId==profile && x.CampaignId==campaign,ct);
    public Task<AdmissionStage?> StageAsync(int id,CancellationToken ct) => db.Stages.Include(x=>x.Campaign).SingleOrDefaultAsync(x=>x.Id==id,ct);
    public Task<int?> NextStageAsync(int campaign,DateTimeOffset now,CancellationToken ct) => db.Stages.Where(x=>x.CampaignId==campaign && x.ApplicationsCloseUtc>now)
        .OrderBy(x=>x.Sequence).Select(x=>(int?)x.Id).FirstOrDefaultAsync(ct);
    public Task<List<SchoolClass>> ClassesAsync(IReadOnlyCollection<int> ids,CancellationToken ct) => db.Classes.Where(x=>ids.Contains(x.Id)).Include(x=>x.Campaign).Include(x=>x.School).Include(x=>x.Program)
        .Include(x=>x.EligibilitySubject).Include(x=>x.ScoreFormula).ThenInclude(x=>x.Components).ThenInclude(x=>x.Subject).ToListAsync(ct);
    public Task<List<ExamSubject>> SubjectsAsync(IReadOnlyCollection<int> ids,CancellationToken ct) => db.Subjects.Where(x=>ids.Contains(x.Id)).ToListAsync(ct);
    public Task<List<int>> AllowedSubjectsAsync(int campaign,CancellationToken ct) => db.Subjects.Where(s=>s.IsActive && db.Classes.Any(c=>c.CampaignId==campaign && c.IsActive && (c.EligibilitySubjectId==s.Id || c.ScoreFormula.Components.Any(i=>i.SubjectId==s.Id)))).Select(x=>x.Id).ToListAsync(ct);
    public void Add(Application value) => db.Applications.Add(value);
    public async Task ClearResultsAsync(Application app,CancellationToken ct)
    { db.ExamResults.RemoveRange(app.ExamResults); await db.SaveChangesAsync(ct); app.ExamResults.Clear(); }
    public async Task ClearPreferencesAsync(Application app,CancellationToken ct)
    { db.ApplicationPreferences.RemoveRange(app.Preferences); await db.SaveChangesAsync(ct); app.Preferences.Clear(); }
    public Task<bool> RetainFileAsync(Guid key,DateTimeOffset cutoff,CancellationToken ct) => db.ApplicationDocuments.AnyAsync(x=>x.StorageKey==key
        && (!x.CanPurgeFile || x.RemovedUtc==null || x.RemovedUtc>cutoff),ct);
}
