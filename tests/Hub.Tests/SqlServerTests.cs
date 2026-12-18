using System.Data.Common;
using Hub;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class SqlServerTests
{
    [SqlServerFact]
    [Trait("Category", "SqlServer")]
    public async Task MigrationsCreateReportingObjectsAndQueriesReturnKnownResults()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("TEST_SQLSERVER"))
        {
            InitialCatalog = $"HubTest_{Guid.NewGuid():N}"
        };
        var options = new DbContextOptionsBuilder<HubDb>().UseSqlServer(connection.ConnectionString).Options;
        await using var db = new HubDb(options);
        try
        {
            await db.Database.MigrateAsync();

            var created = DateTime.UtcNow.Date.AddDays(-2);
            var due = created.AddHours(8);
            var responseDue = created.AddMinutes(30);
            db.Groups.AddRange(
                new GroupEntity { Id = 10, Name = "Access" },
                new GroupEntity { Id = 20, Name = "Equipment" });
            db.Tickets.AddRange(
                new TicketEntity
                {
                    Id = 101,
                    Subject = "Open breach",
                    Status = 2,
                    GroupId = 10,
                    CreatedAt = created,
                    UpdatedAt = created,
                    DueBy = due,
                    FrDueBy = responseDue,
                    FirstRespondedAt = created.AddMinutes(15)
                },
                new TicketEntity
                {
                    Id = 102,
                    Subject = "Resolved within SLA",
                    Status = 4,
                    GroupId = 10,
                    CreatedAt = created,
                    UpdatedAt = created,
                    DueBy = due,
                    FrDueBy = responseDue,
                    FirstRespondedAt = created.AddMinutes(60),
                    ResolvedAt = created.AddHours(4)
                },
                new TicketEntity
                {
                    Id = 103,
                    Subject = "Resolved after SLA",
                    Status = 4,
                    GroupId = 20,
                    CreatedAt = created,
                    UpdatedAt = created,
                    DueBy = due,
                    FrDueBy = responseDue,
                    FirstRespondedAt = created.AddMinutes(15),
                    ResolvedAt = created.AddHours(10)
                },
                new TicketEntity
                {
                    Id = 104,
                    Subject = "Outside reporting window",
                    Status = 4,
                    GroupId = 10,
                    CreatedAt = created.AddDays(-30),
                    UpdatedAt = created.AddDays(-30),
                    DueBy = created.AddDays(-29),
                    FrDueBy = created.AddDays(-29),
                    FirstRespondedAt = created.AddDays(-30),
                    ResolvedAt = created.AddDays(-30)
                });
            var warranty = created.AddMonths(6);
            db.Assets.Add(new AssetEntity
            {
                Id = 301,
                DisplayId = 301,
                Name = "Laptop 301",
                UpdatedAt = created,
                WarrantyExpires = warranty
            });
            await db.SaveChangesAsync();

            await db.Database.OpenConnectionAsync();
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT TicketId, GroupId, DueBy FROM dbo.vw_SlaBreach";
            await using (var reader = await command.ExecuteReaderAsync())
            {
                Assert.True(await reader.ReadAsync());
                Assert.Equal(101L, reader.GetInt64(0));
                Assert.Equal(10L, reader.GetInt64(1));
                Assert.Equal(due, reader.GetDateTime(2));
                Assert.False(await reader.ReadAsync());
            }
            command.CommandText = "SELECT GroupId, TicketCount, AverageAgeHours FROM dbo.vw_TicketAgingByGroup";
            await using (var reader = await command.ExecuteReaderAsync())
            {
                Assert.True(await reader.ReadAsync());
                Assert.Equal(10L, reader.GetInt64(0));
                Assert.Equal(1, Convert.ToInt32(reader.GetValue(1)));
                Assert.InRange(Convert.ToDouble(reader.GetValue(2)), 48, 73);
                Assert.False(await reader.ReadAsync());
            }
            command.CommandText = "SELECT AssetId, Name, WarrantyExpires FROM dbo.vw_AssetWarranty";
            await using (var reader = await command.ExecuteReaderAsync())
            {
                Assert.True(await reader.ReadAsync());
                Assert.Equal(301L, reader.GetInt64(0));
                Assert.Equal("Laptop 301", reader.GetString(1));
                Assert.Equal(warranty, reader.GetDateTime(2));
                Assert.False(await reader.ReadAsync());
            }
            command.CommandText = "EXEC dbo.usp_SlaMetricsByGroup @From, @To";
            command.Parameters.Add(new SqlParameter("@From", created));
            command.Parameters.Add(new SqlParameter("@To", created.AddDays(1)));
            await using (var reader = await command.ExecuteReaderAsync())
            {
                var rows = new Dictionary<long, int[]>();
                while (await reader.ReadAsync())
                {
                    rows.Add(reader.GetInt64(reader.GetOrdinal("GroupId")),
                    [
                        ReadInt(reader, "TicketCount"),
                        ReadInt(reader, "FirstResponseMet"),
                        ReadInt(reader, "FirstResponseBreached"),
                        ReadInt(reader, "ResolutionMet"),
                        ReadInt(reader, "ResolutionBreached")
                    ]);
                }
                Assert.Equal(2, rows.Count);
                Assert.Equal([2, 1, 1, 1, 1], rows[10]);
                Assert.Equal([1, 1, 0, 0, 1], rows[20]);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static int ReadInt(DbDataReader reader, string name) =>
        Convert.ToInt32(reader.GetValue(reader.GetOrdinal(name)));
}
