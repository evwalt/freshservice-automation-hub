using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hub;

[DbContext(typeof(HubDb))]
[Migration("202612180001_Initial")]
public sealed class Initial : Migration
{
    protected override void Up(MigrationBuilder migration)
    {
        migration.CreateTable("Snapshots", table => new
        {
            Resource = table.Column<string>(maxLength: 64),
            Id = table.Column<long>(),
            Json = table.Column<string>(),
            UpdatedAt = table.Column<DateTime>(),
            Subject = table.Column<string>(nullable: true),
            GroupId = table.Column<long>(nullable: true),
            Status = table.Column<int>(),
            CreatedAt = table.Column<DateTime>(nullable: true),
            DueBy = table.Column<DateTime>(nullable: true),
            FirstRespondedAt = table.Column<DateTime>(nullable: true),
            WarrantyExpires = table.Column<DateTime>(nullable: true)
        }, constraints: table => table.PrimaryKey("PK_Snapshots", x => new { x.Resource, x.Id }));
        migration.CreateIndex("IX_Snapshots_Resource_GroupId_Status", "Snapshots", new[] { "Resource", "GroupId", "Status" });
        migration.CreateTable("Events", table => new
        {
            Id = table.Column<string>(maxLength: 200),
            ProcessedAt = table.Column<DateTime>()
        }, constraints: table => table.PrimaryKey("PK_Events", x => x.Id));
        migration.CreateTable("Audits", table => new
        {
            Id = table.Column<long>().Annotation("SqlServer:Identity", "1, 1").Annotation("Sqlite:Autoincrement", true),
            Action = table.Column<string>(),
            At = table.Column<DateTime>()
        }, constraints: table => table.PrimaryKey("PK_Audits", x => x.Id));

        if (ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
        {
            migration.Sql("""
                EXEC(N'CREATE VIEW dbo.SlaBreach AS
                SELECT * FROM Snapshots
                WHERE Resource = ''tickets'' AND Status NOT IN (4, 5) AND DueBy < SYSUTCDATETIME()');
                """);
            migration.Sql("""
                EXEC(N'CREATE VIEW dbo.TicketAging AS
                SELECT GroupId, COUNT(*) AS TicketCount,
                       AVG(DATEDIFF(hour, CreatedAt, SYSUTCDATETIME())) AS AverageAgeHours
                FROM Snapshots
                WHERE Resource = ''tickets'' AND Status NOT IN (4, 5)
                GROUP BY GroupId');
                """);
            migration.Sql("""
                EXEC(N'CREATE VIEW dbo.AssetWarranty AS
                SELECT Id, Subject, WarrantyExpires FROM Snapshots WHERE Resource = ''assets''');
                """);
            migration.Sql("""
                EXEC(N'CREATE PROCEDURE dbo.SlaMetrics @GroupId bigint, @From datetime2, @To datetime2 AS
                SELECT COUNT(*) AS TicketCount,
                       AVG(DATEDIFF(minute, CreatedAt, FirstRespondedAt)) AS AverageResponseMinutes
                FROM Snapshots
                WHERE Resource = ''tickets'' AND GroupId = @GroupId AND CreatedAt >= @From AND CreatedAt < @To');
                """);
        }
    }

    protected override void Down(MigrationBuilder migration)
    {
        if (ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
        {
            migration.Sql("DROP PROCEDURE dbo.SlaMetrics;");
            migration.Sql("DROP VIEW dbo.SlaBreach, dbo.TicketAging, dbo.AssetWarranty;");
        }
        migration.DropTable("Snapshots");
        migration.DropTable("Events");
        migration.DropTable("Audits");
    }
}
