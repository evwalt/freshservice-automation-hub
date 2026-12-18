using Xunit;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TEST_SQLSERVER")))
        {
            Skip = "Set TEST_SQLSERVER to run the SQL Server integration test.";
        }
    }
}
