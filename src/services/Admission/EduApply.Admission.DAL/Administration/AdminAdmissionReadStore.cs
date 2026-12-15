using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Configuration;
using Microsoft.EntityFrameworkCore;

namespace EduApply.Admission.DAL.Administration;

public sealed class AdminAdmissionReadStore(AdmissionDbContext db)
{
    public async Task<AdminAdmissionTotals> TotalsAsync(DateTimeOffset since, CancellationToken ct)
    {
        var statuses = await db.Applications.GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Count = g.LongCount() }).ToDictionaryAsync(x => x.Status, x => x.Count, ct);
        var submissions = await db.ApplicationStatusHistory
            .Where(item => item.ToStatus == ApplicationStatus.Submitted && item.FromStatus == ApplicationStatus.Draft && item.CreatedUtc >= since)
            .GroupBy(item => item.CreatedUtc.Date)
            .Select(group => new { Date = group.Key, Count = group.LongCount() })
            .OrderBy(item => item.Date).ToArrayAsync(ct);
        var campaigns = await db.Campaigns.OrderBy(c => c.Id)
            .Select(c => new AdminCampaignCount(c.Id, c.Stages.Count, db.Applications.LongCount(a => a.CampaignId == c.Id)))
            .ToArrayAsync(ct);
        return new(await db.CandidateProfiles.LongCountAsync(ct), statuses.Values.Sum(), statuses.GetValueOrDefault(ApplicationStatus.Approved),
            statuses.GetValueOrDefault(ApplicationStatus.Submitted) + statuses.GetValueOrDefault(ApplicationStatus.UnderReview),
            statuses.GetValueOrDefault(ApplicationStatus.ReturnedForCorrection), statuses.GetValueOrDefault(ApplicationStatus.Draft),
            await db.Campaigns.LongCountAsync(c => c.Status == CampaignStatus.Active, ct),
            await db.Classes.Where(c => c.IsActive && c.Campaign.Status == CampaignStatus.Active).SumAsync(c => (long)c.Capacity, ct),
            submissions.Select(item => new AdminSubmissionCount(DateOnly.FromDateTime(item.Date), item.Count)).ToArray(), campaigns);
    }

    public async Task<(IReadOnlyList<AdminApplicationRow> Items, long Total)> ApplicationsAsync(
        int page, int size, int? campaign, int? stage, ApplicationStatus? status, string? search, bool descending, int[] ids, CancellationToken ct)
    {
        var source = from app in db.Applications.AsNoTracking()
        join submission in db.SubmissionSnapshots on new { ApplicationId = app.Id, Revision = app.SubmissionRevision }
            equals new { submission.ApplicationId, submission.Revision } into snapshots
        from snapshot in snapshots.DefaultIfEmpty()
        select new { app.Id, app.RegistrationNumber, app.CampaignId, CampaignName = app.Campaign.Name,
            app.StageId, StageName = app.Stage.Name, CandidateName = snapshot == null ? null : snapshot.CandidateName, app.Status, app.SubmittedUtc, app.SubmissionRevision };
        var rows = source.Where(a => (!campaign.HasValue || a.CampaignId == campaign) &&
            (!stage.HasValue || a.StageId == stage) && (!status.HasValue || a.Status == status) &&
            (search == null || a.RegistrationNumber.ToString().Contains(search) || (a.CandidateName != null && a.CandidateName.Contains(search))));
        if (ids.Length > 0) rows = rows.Where(row => ids.Contains(row.Id));
        var count = await rows.LongCountAsync(ct);
        var ordered = descending ? rows.OrderByDescending(row => row.RegistrationNumber) : rows.OrderBy(row => row.RegistrationNumber);
        return (await PageAsync(ordered.Select(row => new AdminApplicationRow(row.Id, row.RegistrationNumber, row.CampaignId, row.CampaignName, row.StageId, row.StageName, row.CandidateName, row.Status, row.SubmittedUtc, row.SubmissionRevision)), page, size, ct), count);
    }

    public Task<Application?> ApplicationAsync(int id, CancellationToken ct) => db.Applications.AsNoTracking()
        .Include(a => a.Campaign).Include(a => a.Stage).Include(a => a.Submissions.Where(item => item.Revision > 0))
        .Include(a => a.History).AsSplitQuery().SingleOrDefaultAsync(a => a.Id == id, ct);

    public async Task<(IReadOnlyList<AuditLog> Items, long Total)> AuditAsync(int page, int size, string? operation,
        string? search, bool descending, bool administrativeOnly, CancellationToken ct)
    {
        var rows = db.AuditLogs.AsNoTracking().Where(row => (operation == null || row.Operation == operation) &&
            (search == null || row.Operation.Contains(search) || row.ResourceType.Contains(search) ||
            row.ResourceId.Contains(search) || row.ActorId.Contains(search)));
        if (administrativeOnly)
        {
            string[] configurationOperations = ["Create", "Update", "Activate", "Archive", "CreateVersion", "SetStatus"];
            rows = rows.Where(row => configurationOperations.Contains(row.Operation));
        }
        var count = await rows.LongCountAsync(ct);
        var ordered = descending ? rows.OrderByDescending(row => row.CreatedUtc).ThenByDescending(row => row.Id) :
            rows.OrderBy(row => row.CreatedUtc).ThenBy(row => row.Id);
        return (await PageAsync(ordered, page, size, ct), count);
    }

    private static async Task<IReadOnlyList<T>> PageAsync<T>(IQueryable<T> rows, int page, int size, CancellationToken ct)
    {
        var offset = ((long)page - 1) * size;
        return offset > int.MaxValue ? [] : await rows.Skip((int)offset).Take(size).ToArrayAsync(ct);
    }
}
