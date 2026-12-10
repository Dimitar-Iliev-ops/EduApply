namespace EduApply.Integration.Tests;
public sealed class SqlServerTheoryAttribute : TheoryAttribute
{
 public SqlServerTheoryAttribute()
 {
  if(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EDUAPPLY_TEST_SQL_SERVER"))) Skip="Set EDUAPPLY_TEST_SQL_SERVER for actual SQL workflow verification.";
 }
}
