using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL.Configuration;
public sealed class ConfigurationUnitOfWork(AdmissionDbContext db)
{
    public async Task<T> ReadAsync<T>(Func<Task<T>> action,CancellationToken ct)
    {
        await using var transaction=await db.Database.BeginTransactionAsync(ct);
        var result=new SqlParameter("@result",SqlDbType.Int) {Direction=ParameterDirection.Output};
        await db.Database.ExecuteSqlRawAsync("EXEC @result = sys.sp_getapplock @Resource=N'EduApply.Admission.Configuration', @LockMode='Shared', @LockOwner='Transaction', @LockTimeout=10000;",[result],ct);
        if((int)result.Value<0) throw new ConfigurationConflictException();
        var value=await action(); await transaction.CommitAsync(ct); return value;
    }
    public async Task<T> WriteAsync<T>(Func<Task<T>> action, Func<T, AuditLog> audit, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var result = new SqlParameter("@result", SqlDbType.Int) { Direction = ParameterDirection.Output };
        await db.Database.ExecuteSqlRawAsync("EXEC @result = sys.sp_getapplock @Resource=N'EduApply.Admission.Configuration', @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;", [result], ct);
        if ((int)result.Value < 0) throw new ConfigurationConflictException();
        try
        {
            var value = await action();
            await db.SaveChangesAsync(ct);
            db.AuditLogs.Add(audit(value));
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return value;
        }
        catch (DbUpdateConcurrencyException) { throw new ConfigurationConflictException(); }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 or 547 })
        { throw new ConfigurationConflictException(); }
    }
}
