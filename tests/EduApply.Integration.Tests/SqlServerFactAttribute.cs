namespace EduApply.Integration.Tests;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EDUAPPLY_TEST_SQL_SERVER")))
            Skip = "Set EDUAPPLY_TEST_SQL_SERVER to an isolated SQL Server test connection to run real migration checks.";
    }
}
