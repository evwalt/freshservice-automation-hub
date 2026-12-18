using Microsoft.EntityFrameworkCore.Migrations;

namespace Hub.Data.Migrations;

internal static class LegacyUpgrade
{
    public static void Copy(MigrationBuilder migration, string provider)
    {
        if (provider == "Microsoft.EntityFrameworkCore.SqlServer")
        {
            CopySqlServer(migration);
            migration.Sql("DROP PROCEDURE dbo.SlaMetrics;");
            migration.Sql("DROP VIEW dbo.SlaBreach, dbo.TicketAging, dbo.AssetWarranty;");
        }
        else
        {
            CopySqlite(migration);
        }
        migration.DropTable("Snapshots");
        migration.DropTable("Events");
        migration.DropTable("Audits");
    }

    private static void CopySqlServer(MigrationBuilder migration)
    {
        migration.Sql("""
            INSERT INTO Groups (Id, Name)
            SELECT Id, COALESCE(Subject, '') FROM Snapshots WHERE Resource = 'groups';

            INSERT INTO Groups (Id, Name)
            SELECT GroupId, CONCAT('Group ', GroupId)
            FROM Snapshots
            WHERE Resource = 'tickets' AND GroupId IS NOT NULL
              AND NOT EXISTS (SELECT 1 FROM Groups WHERE Id = Snapshots.GroupId)
            GROUP BY GroupId;

            INSERT INTO Agents (Id, FirstName, LastName, Email, Active)
            SELECT Id, COALESCE(JSON_VALUE(Json, '$.first_name'), ''), JSON_VALUE(Json, '$.last_name'),
                   COALESCE(Subject, ''), CASE WHEN JSON_VALUE(Json, '$.active') = 'true' THEN 1 ELSE 0 END
            FROM Snapshots WHERE Resource = 'agents';

            INSERT INTO Groups (Id, Name)
            SELECT CONVERT(bigint, member.value), CONCAT('Group ', member.value)
            FROM Snapshots CROSS APPLY OPENJSON(Json, '$.member_of') member
            WHERE Resource = 'agents'
              AND NOT EXISTS (SELECT 1 FROM Groups WHERE Id = CONVERT(bigint, member.value))
            GROUP BY member.value;

            INSERT INTO AgentGroupMemberships (AgentId, GroupId)
            SELECT DISTINCT Id, CONVERT(bigint, member.value)
            FROM Snapshots CROSS APPLY OPENJSON(Json, '$.member_of') member
            WHERE Resource = 'agents';

            INSERT INTO Tickets (Id, Subject, Status, Priority, GroupId, Category, SubCategory, Type,
                                 CreatedAt, UpdatedAt, DueBy, FrDueBy, FirstRespondedAt)
            SELECT Id, COALESCE(Subject, ''), Status, CONVERT(int, JSON_VALUE(Json, '$.priority')),
                   GroupId, JSON_VALUE(Json, '$.category'), JSON_VALUE(Json, '$.sub_category'), JSON_VALUE(Json, '$.type'),
                   CreatedAt, UpdatedAt, DueBy, TRY_CONVERT(datetime2, JSON_VALUE(Json, '$.fr_due_by')), FirstRespondedAt
            FROM Snapshots WHERE Resource = 'tickets';

            INSERT INTO Changes (Id, Subject, Status, Risk, Impact, PlannedStartDate, PlannedEndDate,
                                 UpdatedAt, RollbackPlan, ApprovalStatus, ApprovalDescription)
            SELECT Id, COALESCE(Subject, ''), Status, CONVERT(int, JSON_VALUE(Json, '$.risk')),
                   CONVERT(int, JSON_VALUE(Json, '$.impact')), TRY_CONVERT(datetime2, JSON_VALUE(Json, '$.planned_start_date')),
                   TRY_CONVERT(datetime2, JSON_VALUE(Json, '$.planned_end_date')), UpdatedAt,
                   JSON_VALUE(Json, '$.custom_fields.rollback_plan'), TRY_CONVERT(int, JSON_VALUE(Json, '$.approval_status')),
                   JSON_VALUE(Json, '$.custom_fields.approval_status')
            FROM Snapshots WHERE Resource = 'changes';

            INSERT INTO Assets (Id, DisplayId, Name, UserId, UpdatedAt, WarrantyExpires)
            SELECT CONVERT(bigint, JSON_VALUE(Json, '$.id')), Id, COALESCE(Subject, ''),
                   TRY_CONVERT(bigint, JSON_VALUE(Json, '$.user_id')), UpdatedAt, WarrantyExpires
            FROM Snapshots WHERE Resource = 'assets';

            INSERT INTO WebhookEvents (Id, Step, ProcessedAt)
            SELECT CASE WHEN Id LIKE '%:Access' THEN LEFT(Id, LEN(Id) - 7)
                        WHEN Id LIKE '%:Equipment' THEN LEFT(Id, LEN(Id) - 10)
                        WHEN Id LIKE '%:Accounts' THEN LEFT(Id, LEN(Id) - 9)
                        ELSE Id END,
                   CASE WHEN Id LIKE '%:Access' THEN 'Access'
                        WHEN Id LIKE '%:Equipment' THEN 'Equipment'
                        WHEN Id LIKE '%:Accounts' THEN 'Accounts'
                        ELSE '' END,
                   ProcessedAt
            FROM Events;

            SET IDENTITY_INSERT AccessAuditEntries ON;
            INSERT INTO AccessAuditEntries (Id, AgentId, Email, Active, Groups, Reason, At)
            SELECT Id, CONVERT(bigint, JSON_VALUE(Action, '$.AgentId')), JSON_VALUE(Action, '$.Email'),
                   CASE WHEN JSON_VALUE(Action, '$.Active') = 'true' THEN 1 ELSE 0 END,
                   COALESCE((SELECT STRING_AGG(value, ';') FROM OPENJSON(Action, '$.Groups')), ''),
                   JSON_VALUE(Action, '$.Reason'), At
            FROM Audits;
            SET IDENTITY_INSERT AccessAuditEntries OFF;
            """);
        CopyCheckpoints(migration);
    }

    private static void CopySqlite(MigrationBuilder migration)
    {
        migration.Sql("""
            INSERT INTO Groups (Id, Name)
            SELECT Id, COALESCE(Subject, '') FROM Snapshots WHERE Resource = 'groups';

            INSERT OR IGNORE INTO Groups (Id, Name)
            SELECT GroupId, 'Group ' || GroupId FROM Snapshots
            WHERE Resource = 'tickets' AND GroupId IS NOT NULL;

            INSERT INTO Agents (Id, FirstName, LastName, Email, Active)
            SELECT Id, COALESCE(json_extract(Json, '$.first_name'), ''), json_extract(Json, '$.last_name'),
                   COALESCE(Subject, ''), json_extract(Json, '$.active')
            FROM Snapshots WHERE Resource = 'agents';

            INSERT OR IGNORE INTO Groups (Id, Name)
            SELECT member.value, 'Group ' || member.value
            FROM Snapshots, json_each(Snapshots.Json, '$.member_of') member
            WHERE Resource = 'agents';

            INSERT INTO AgentGroupMemberships (AgentId, GroupId)
            SELECT DISTINCT Snapshots.Id, member.value
            FROM Snapshots, json_each(Snapshots.Json, '$.member_of') member WHERE Resource = 'agents';

            INSERT INTO Tickets (Id, Subject, Status, Priority, GroupId, Category, SubCategory, Type,
                                 CreatedAt, UpdatedAt, DueBy, FrDueBy, FirstRespondedAt)
            SELECT Id, COALESCE(Subject, ''), Status, json_extract(Json, '$.priority'), GroupId,
                   json_extract(Json, '$.category'), json_extract(Json, '$.sub_category'), json_extract(Json, '$.type'),
                   CreatedAt, UpdatedAt, DueBy, json_extract(Json, '$.fr_due_by'), FirstRespondedAt
            FROM Snapshots WHERE Resource = 'tickets';

            INSERT INTO Changes (Id, Subject, Status, Risk, Impact, PlannedStartDate, PlannedEndDate,
                                 UpdatedAt, RollbackPlan, ApprovalStatus, ApprovalDescription)
            SELECT Id, COALESCE(Subject, ''), Status, json_extract(Json, '$.risk'), json_extract(Json, '$.impact'),
                   json_extract(Json, '$.planned_start_date'), json_extract(Json, '$.planned_end_date'), UpdatedAt,
                   json_extract(Json, '$.custom_fields.rollback_plan'), json_extract(Json, '$.approval_status'),
                   json_extract(Json, '$.custom_fields.approval_status')
            FROM Snapshots WHERE Resource = 'changes';

            INSERT INTO Assets (Id, DisplayId, Name, UserId, UpdatedAt, WarrantyExpires)
            SELECT json_extract(Json, '$.id'), Id, COALESCE(Subject, ''), json_extract(Json, '$.user_id'),
                   UpdatedAt, WarrantyExpires
            FROM Snapshots WHERE Resource = 'assets';

            INSERT INTO WebhookEvents (Id, Step, ProcessedAt)
            SELECT CASE WHEN Id LIKE '%:Access' THEN substr(Id, 1, length(Id) - 7)
                        WHEN Id LIKE '%:Equipment' THEN substr(Id, 1, length(Id) - 10)
                        WHEN Id LIKE '%:Accounts' THEN substr(Id, 1, length(Id) - 9)
                        ELSE Id END,
                   CASE WHEN Id LIKE '%:Access' THEN 'Access'
                        WHEN Id LIKE '%:Equipment' THEN 'Equipment'
                        WHEN Id LIKE '%:Accounts' THEN 'Accounts'
                        ELSE '' END,
                   ProcessedAt
            FROM Events;

            INSERT INTO AccessAuditEntries (Id, AgentId, Email, Active, Groups, Reason, At)
            SELECT Id, json_extract(Action, '$.AgentId'), json_extract(Action, '$.Email'), json_extract(Action, '$.Active'),
                   COALESCE((SELECT group_concat(value, ';') FROM json_each(Action, '$.Groups')), ''),
                   json_extract(Action, '$.Reason'), At
            FROM Audits;
            """);
        CopyCheckpoints(migration);
    }

    private static void CopyCheckpoints(MigrationBuilder migration)
    {
        migration.Sql("""
            INSERT INTO SyncCheckpoints (Resource, UpdatedSince)
            SELECT Resource, MAX(UpdatedAt) FROM Snapshots
            WHERE Resource IN ('tickets', 'changes', 'assets')
            GROUP BY Resource;
            """);
    }
}
