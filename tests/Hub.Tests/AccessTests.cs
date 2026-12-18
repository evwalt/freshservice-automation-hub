using Hub;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class AccessTests
{
    [Fact]
    public async Task ApprovalRequiredAndStaleAgentFlagged()
    {
        await using var db = new HubDb(new DbContextOptionsBuilder<HubDb>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync(); await db.Database.EnsureCreatedAsync();
        var api = new RecordingApi();
        api.Agents.Add(new Agent(1,"Alex",null,"alex@example.test",true,[10]));
        api.Agents.Add(new Agent(2,"Sam",null,"sam@example.test",true,[20]));
        var service = new Reconciliation(api,db);
        const string roster = "email,active,groups\nalex@example.test,true,10;30";
        var plan = await service.Preview(roster);
        Assert.Equal(2, plan.Changes.Count);
        Assert.False(plan.Changes[1].Active);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.Apply(new(roster,"wrong")));
        Assert.Empty(api.Writes);
        Assert.Equal(2, await service.Apply(new(roster,plan.ApprovalToken)));
        Assert.Equal(2, await db.AccessAuditEntries.CountAsync());
    }
}
