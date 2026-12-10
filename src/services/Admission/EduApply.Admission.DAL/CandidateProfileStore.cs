using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL;
public sealed class CandidateProfileStore(AdmissionDbContext db)
{
    public async Task<CandidateAdmissionProfile> ProvisionAsync(string subjectId, string fullName, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var result = new Microsoft.Data.SqlClient.SqlParameter("@result", System.Data.SqlDbType.Int) { Direction = System.Data.ParameterDirection.Output };
        var key = new Microsoft.Data.SqlClient.SqlParameter("@resource", "EduApply.Admission.Profile." + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(subjectId))));
        await db.Database.ExecuteSqlRawAsync("EXEC @result = sys.sp_getapplock @Resource=@resource, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;", [result, key], ct);
        if ((int)result.Value < 0) throw new InvalidOperationException("Profile provisioning lock unavailable.");
        var profile = await db.CandidateProfiles.SingleOrDefaultAsync(x => x.IdentitySubjectId == subjectId, ct);
        if (profile is not null && profile.FullName != fullName) throw new InvalidOperationException("profile_payload_conflict");
        if (profile is null)
        {
            profile = new CandidateAdmissionProfile { IdentitySubjectId = subjectId, FullName = fullName };
            db.CandidateProfiles.Add(profile); await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct); return profile;
    }
}
