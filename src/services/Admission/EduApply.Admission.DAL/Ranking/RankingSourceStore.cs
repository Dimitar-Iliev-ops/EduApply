using Microsoft.EntityFrameworkCore;
using EduApply.Admission.DAL.Configuration;
using EduApply.Admission.DAL.Applications;
namespace EduApply.Admission.DAL.Ranking;
public sealed class RankingSourceStore(AdmissionDbContext db)
{
 public Task<AdmissionRankingSnapshot?> ExistingAsync(Guid request,CancellationToken ct)=>db.Set<AdmissionRankingSnapshot>().AsNoTracking().SingleOrDefaultAsync(x=>x.RequestId==request,ct);
 public Task<AdmissionRankingSnapshot?> GetAsync(Guid id,CancellationToken ct)=>db.Set<AdmissionRankingSnapshot>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);
 public Task<AdmissionStage?> StageAsync(int id,CancellationToken ct)=>db.Stages.AsNoTracking().Include(x=>x.Campaign).SingleOrDefaultAsync(x=>x.Id==id,ct);
 public Task<List<int>> ClassesAsync(int campaign,CancellationToken ct)=>db.Classes.AsNoTracking().Where(x=>x.CampaignId==campaign&&x.IsActive).OrderBy(x=>x.Id).Select(x=>x.Id).ToListAsync(ct);
 public Task<List<Application>> ApprovedAsync(int campaign,int stage,CancellationToken ct)=>db.Applications.AsNoTrackingWithIdentityResolution().Where(x=>x.CampaignId==campaign&&x.StageId==stage&&x.Status==ApplicationStatus.Approved&&x.Reviews.Any(r=>r.SubmissionRevision==x.SubmissionRevision&&r.Status==EduApply.Admission.DAL.Reviews.ReviewStatus.Completed&&r.Decision==EduApply.Admission.DAL.Reviews.ReviewDecision.Approved))
  .Include(x=>x.CandidateProfile).Include(x=>x.Campaign).Include(x=>x.Stage).Include(x=>x.Documents).Include(x=>x.Submissions).Include(x=>x.Reviews).AsSplitQuery().OrderBy(x=>x.RegistrationNumber).Take(2001).ToListAsync(ct);
 public void Add(AdmissionRankingSnapshot value)=>db.Set<AdmissionRankingSnapshot>().Add(value);
}
