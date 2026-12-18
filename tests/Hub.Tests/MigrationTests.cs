using Hub;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

public class MigrationTests
{
    [Fact]
    public async Task ExistingSnapshotDatabaseRetainsOperationalDataAuditAndWebhookHistoryAfterUpgrade()
    {
        await using var db = new HubDb(
            new DbContextOptionsBuilder<HubDb>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();

        var oldMigration = db.Database.GetMigrations().First();
        // Resolve the legacy identifier through EF's naming convention; its timestamp predates the current format.
        var migrationName = db.GetService<IMigrationsIdGenerator>().GetName(oldMigration);
        await db.GetService<IMigrator>().MigrateAsync(migrationName);

        var createdAt = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        var updatedAt = createdAt.AddHours(1);
        var ticketJson = """
            {"priority":2,"category":"Hardware","sub_category":"Laptop","type":"Incident"}
            """;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO Snapshots (Resource, Id, Json, UpdatedAt, Subject, GroupId, Status, CreatedAt)
            VALUES ('tickets', 101, {ticketJson}, {updatedAt}, 'Original ticket', 10, 2, {createdAt})
            """);
        var agentJson = """
            {"id":1,"first_name":"Alex","last_name":"Chen","active":true,"member_of":[10,20]}
            """;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO Snapshots (Resource, Id, Json, UpdatedAt, Subject, Status)
            VALUES ('agents', 1, {agentJson}, {updatedAt}, 'alex@example.test', 0)
            """);
        var auditJson = """
            {"AgentId":1,"Email":"alex@example.test","Active":true,"Groups":[10,20],"Reason":"Membership mismatch"}
            """;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO Audits (Action, At) VALUES ({auditJson}, {updatedAt})
            """);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO Events (Id, ProcessedAt) VALUES ('old-event', {updatedAt}), ('old-event:Access', {updatedAt})
            """);

        await db.Database.MigrateAsync();

        var ticket = Assert.Single(await db.Tickets.ToListAsync());
        Assert.Equal("Original ticket", ticket.Subject);
        Assert.Equal("Laptop", ticket.SubCategory);
        Assert.Equal(10L, ticket.GroupId);
        Assert.Equal(updatedAt, (await db.SyncCheckpoints.FindAsync("tickets"))!.UpdatedSince);

        var agent = Assert.Single(await db.Agents.Include(x => x.Memberships).ToListAsync());
        Assert.Equal("Alex", agent.FirstName);
        Assert.Equal([10L, 20L], agent.Memberships.Select(x => x.GroupId).Order());
        Assert.Equal(2, await db.Groups.CountAsync());

        var audit = Assert.Single(await db.AccessAuditEntries.ToListAsync());
        Assert.Equal(1L, audit.AgentId);
        Assert.Equal("10;20", audit.Groups);
        Assert.Equal("Membership mismatch", audit.Reason);
        Assert.Equal(["", "Access"], await db.WebhookEvents.Where(x => x.Id == "old-event")
            .OrderBy(x => x.Step).Select(x => x.Step).ToListAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }
}
