using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hub;

[DbContext(typeof(HubDb))]
[Migration("20261218174650_SqlServerReporting")]
public sealed class SqlServerReporting : Migration
{
    protected override void Up(MigrationBuilder migration)
    {
        if (ActiveProvider != "Microsoft.EntityFrameworkCore.SqlServer")
        {
            return;
        }

        migration.Sql("""
            EXEC(N'CREATE VIEW dbo.vw_SlaBreach AS
            SELECT Id AS TicketId, GroupId, Subject, DueBy
            FROM dbo.Tickets
            WHERE Status NOT IN (4, 5)
              AND DueBy < SYSUTCDATETIME();');
            """);
        migration.Sql("""
            EXEC(N'CREATE VIEW dbo.vw_TicketAgingByGroup AS
            SELECT GroupId, COUNT(*) AS TicketCount,
                   AVG(CAST(DATEDIFF_BIG(second, CreatedAt, SYSUTCDATETIME()) AS float) / 3600.0) AS AverageAgeHours
            FROM dbo.Tickets
            WHERE Status NOT IN (4, 5)
            GROUP BY GroupId;');
            """);
        migration.Sql("""
            EXEC(N'CREATE VIEW dbo.vw_AssetWarranty AS
            SELECT Id AS AssetId, DisplayId, Name, UserId, WarrantyExpires
            FROM dbo.Assets;');
            """);
        migration.Sql("""
            EXEC(N'CREATE PROCEDURE dbo.usp_SlaMetricsByGroup
                @From datetime2,
                @To datetime2
            AS
            BEGIN
                SET NOCOUNT ON;
                WITH PeriodTickets AS (
                    SELECT GroupId, FirstRespondedAt, FrDueBy, ResolvedAt, DueBy
                    FROM dbo.Tickets
                    WHERE CreatedAt >= @From AND CreatedAt < @To
                ),
                SlaResults AS (
                    SELECT GroupId,
                        CASE WHEN FirstRespondedAt <= FrDueBy THEN 1 ELSE 0 END AS FirstResponseMet,
                        CASE WHEN COALESCE(FirstRespondedAt, SYSUTCDATETIME()) > FrDueBy THEN 1 ELSE 0 END AS FirstResponseBreached,
                        CASE WHEN ResolvedAt <= DueBy THEN 1 ELSE 0 END AS ResolutionMet,
                        CASE WHEN COALESCE(ResolvedAt, SYSUTCDATETIME()) > DueBy THEN 1 ELSE 0 END AS ResolutionBreached
                    FROM PeriodTickets
                )
                SELECT GroupId, COUNT(*) AS TicketCount,
                       SUM(FirstResponseMet) AS FirstResponseMet,
                       SUM(FirstResponseBreached) AS FirstResponseBreached,
                       SUM(ResolutionMet) AS ResolutionMet,
                       SUM(ResolutionBreached) AS ResolutionBreached
                FROM SlaResults
                GROUP BY GroupId;
            END;');
            """);
    }

    protected override void Down(MigrationBuilder migration)
    {
        if (ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
        {
            migration.Sql("DROP PROCEDURE dbo.usp_SlaMetricsByGroup;");
            migration.Sql("DROP VIEW dbo.vw_SlaBreach, dbo.vw_TicketAgingByGroup, dbo.vw_AssetWarranty;");
        }
    }
}
