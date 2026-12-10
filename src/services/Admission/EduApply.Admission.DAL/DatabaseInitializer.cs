using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
namespace EduApply.Admission.DAL;
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IConfiguration configuration, CancellationToken cancellationToken)
    {
        var runtime = new SqlConnectionStringBuilder(configuration["Database:ConnectionString"]
            ?? throw new InvalidOperationException("The owning runtime database must be configured."));
        var admin = new SqlConnectionStringBuilder(configuration["Migration:ConnectionString"]
            ?? throw new InvalidOperationException("Explicit migration credentials are required."));
        if (runtime.InitialCatalog != admin.InitialCatalog || !string.Equals(runtime.DataSource, admin.DataSource, StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(admin.InitialCatalog) || new[] { "master", "model", "tempdb", "msdb" }.Contains(admin.InitialCatalog, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Migration and runtime connections must target the same owned non-system database.");
        var databaseName = admin.InitialCatalog;
        var masterSettings = new SqlConnectionStringBuilder(admin.ConnectionString) { InitialCatalog = "master", ConnectTimeout = 3, ConnectRetryCount = 0 };
        await using var master = new SqlConnection(masterSettings.ConnectionString);
        for (var attempt = 0; ; attempt++)
        {
            try { await master.OpenAsync(cancellationToken); break; }
            catch (SqlException) when (attempt < 4) { await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken); }
        }
        // A SQL session lock covers initial database creation, EF migration and principal provisioning.
        await using var migrationLock = master.CreateCommand();
        migrationLock.CommandText = "DECLARE @result int; EXEC @result = sys.sp_getapplock @Resource=@resource, @LockMode='Exclusive', @LockOwner='Session', @LockTimeout=30000; SELECT @result;";
        migrationLock.CommandTimeout = 35;
        migrationLock.Parameters.AddWithValue("@resource", $"EduApply.{databaseName}.migrations");
        if (Convert.ToInt32(await migrationLock.ExecuteScalarAsync(cancellationToken)) < 0)
            throw new InvalidOperationException("Could not acquire the owning migration lock.");
        try
        {
            await using var db = new AdmissionDbContext(new DbContextOptionsBuilder<AdmissionDbContext>().UseSqlServer(admin.ConnectionString).Options);
            await db.Database.MigrateAsync(cancellationToken);
            if (!runtime.IntegratedSecurity)
            {
                if (runtime.UserID != "eduapply_admission" || string.IsNullOrWhiteSpace(runtime.Password))
                    throw new InvalidOperationException("A distinct owning runtime login is required.");
                await using var login = master.CreateCommand();
                login.CommandText = "IF NOT EXISTS (SELECT 1 FROM sys.sql_logins WHERE name=@login) BEGIN DECLARE @sql nvarchar(max)=N'CREATE LOGIN '+QUOTENAME(@login)+N' WITH PASSWORD = '+QUOTENAME(@password, CHAR(39))+N', CHECK_POLICY=ON'; EXEC sys.sp_executesql @sql; END";
                login.Parameters.AddWithValue("@login", runtime.UserID);
                login.Parameters.AddWithValue("@password", runtime.Password);
                await login.ExecuteNonQueryAsync(cancellationToken);
                await using var target = new SqlConnection(admin.ConnectionString);
                await target.OpenAsync(cancellationToken);
                await using var permissions = target.CreateCommand();
                permissions.CommandText = "DECLARE @sql nvarchar(max); IF USER_ID(@login) IS NULL BEGIN SET @sql=N'CREATE USER '+QUOTENAME(@login)+N' FOR LOGIN '+QUOTENAME(@login)+N';'; EXEC sys.sp_executesql @sql; END; IF IS_ROLEMEMBER('db_datareader', @login) <> 1 BEGIN SET @sql=N'ALTER ROLE db_datareader ADD MEMBER '+QUOTENAME(@login)+N';'; EXEC sys.sp_executesql @sql; END; IF IS_ROLEMEMBER('db_datawriter', @login) <> 1 BEGIN SET @sql=N'ALTER ROLE db_datawriter ADD MEMBER '+QUOTENAME(@login)+N';'; EXEC sys.sp_executesql @sql; END; SET @sql=N'DENY INSERT, UPDATE, DELETE ON OBJECT::dbo.__EFMigrationsHistory TO '+QUOTENAME(@login)+N';'; EXEC sys.sp_executesql @sql;";
                permissions.Parameters.AddWithValue("@login", runtime.UserID);
                await permissions.ExecuteNonQueryAsync(cancellationToken);
            }
            // Do not silently rotate an existing login: fail if the provided runtime credential is wrong.
            await using var runtimeProbe = new SqlConnection(runtime.ConnectionString);
            await runtimeProbe.OpenAsync(cancellationToken);
        }
        finally
        {
            await using var release = master.CreateCommand();
            release.CommandText = "EXEC sys.sp_releaseapplock @Resource=@resource, @LockOwner='Session';";
            release.Parameters.AddWithValue("@resource", $"EduApply.{databaseName}.migrations");
            await release.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }
}
