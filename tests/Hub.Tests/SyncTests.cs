using Hub;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class SyncTests
{
    [Fact]
    public async Task ResourceCheckpointAdvancesOnlyFromReturnedUpdatesAndSurvivesNewServiceInstance()
    {
        await using var db = new HubDb(
            new DbContextOptionsBuilder<HubDb>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.MigrateAsync();

        var first = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        var second = first.AddHours(1);
        var api = new RecordingApi();
        api.Groups.Add(new Group(10, "Access"));
        api.Tickets.Add(new Ticket(101, "Original", 2, 2, 10, null, null, first, first, null, null, null));
        api.Changes.Add(new Change(201, "Patch", 1, 2, 2, first, first, first, null));
        api.Assets.Add(new Asset(301, 301, "Laptop", null, first, null));

        await new Services(db, api).Sync();

        Assert.Equal(first, (await db.SyncCheckpoints.FindAsync("tickets"))!.UpdatedSince);
        Assert.Equal(first, (await db.SyncCheckpoints.FindAsync("changes"))!.UpdatedSince);
        Assert.Equal(first, (await db.SyncCheckpoints.FindAsync("assets"))!.UpdatedSince);
        Assert.Single(await db.Tickets.ToListAsync());

        api.Tickets[0] = api.Tickets[0] with { Subject = "Updated", UpdatedAt = second };
        api.Tickets.Add(new Ticket(102, "New", 2, 2, 10, null, null, second, second, null, null, null));
        api.Reads.Clear();
        db.ChangeTracker.Clear();
        await new Services(db, api).Sync();

        Assert.Equal(first.AddSeconds(-1), api.Reads.Single(x => x.Resource == "tickets").Since);
        Assert.Equal(first.AddSeconds(-1), api.Reads.Single(x => x.Resource == "changes").Since);
        Assert.Equal(first.AddSeconds(-1), api.Reads.Single(x => x.Resource == "assets").Since);
        Assert.Equal(second, (await db.SyncCheckpoints.FindAsync("tickets"))!.UpdatedSince);
        Assert.Equal(first, (await db.SyncCheckpoints.FindAsync("changes"))!.UpdatedSince);
        Assert.Equal(first, (await db.SyncCheckpoints.FindAsync("assets"))!.UpdatedSince);
        Assert.Equal(2, await db.Tickets.CountAsync());
        Assert.Equal("Updated", (await db.Tickets.FindAsync(101L))!.Subject);
    }
}
