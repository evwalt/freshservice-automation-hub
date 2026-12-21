using Hub;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class AccessTests
{
    private const string Roster =
        """
        email,active,groups
        alex@example.test,true,10;30
        jamie@example.test,true,20
        morgan@example.test,true,30
        taylor@example.test,false,
        """;

    [Fact]
    public async Task PreviewFindsMembershipChangesInactiveAgentAndStaleAgentWithoutWrites()
    {
        await using var db = await CreateDatabase();
        var api = CreateApi();
        var service = new Reconciliation(api, db);

        var plan = await service.Preview(Roster);

        Assert.Collection(plan.Changes,
            alex =>
            {
                Assert.Equal(1, alex.AgentId);
                Assert.True(alex.Active);
                Assert.Equal([10L, 30L], alex.Groups);
            },
            jamie =>
            {
                Assert.Equal(2, jamie.AgentId);
                Assert.True(jamie.Active);
                Assert.Equal([20L], jamie.Groups);
            },
            morgan =>
            {
                Assert.Equal(3, morgan.AgentId);
                Assert.True(morgan.Active);
                Assert.Equal([30L], morgan.Groups);
            },
            taylor =>
            {
                Assert.Equal(4, taylor.AgentId);
                Assert.False(taylor.Active);
                Assert.Empty(taylor.Groups);
            },
            stale =>
            {
                Assert.Equal(5, stale.AgentId);
                Assert.False(stale.Active);
                Assert.Empty(stale.Groups);
                Assert.Equal("Missing from roster", stale.Reason);
            });
        Assert.Empty(api.Writes);
        Assert.Equal(0, await db.AccessAuditEntries.CountAsync());
    }

    [Fact]
    public async Task ApplyRejectsMissingInvalidOrStaleApprovalAndOnlyAuditsApprovedChanges()
    {
        await using var db = await CreateDatabase();
        var api = CreateApi();
        var service = new Reconciliation(api, db);

        var plan = await service.Preview(Roster);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.Apply(new(Roster, null)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.Apply(new(Roster, "wrong")));
        api.Agents[0] = api.Agents[0] with { MemberOf = [10, 30] };
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.Apply(new(Roster, plan.ApprovalToken)));
        Assert.Empty(api.Writes);
        Assert.Equal(0, await db.AccessAuditEntries.CountAsync());

        var updatedPlan = await service.Preview(Roster);
        Assert.Equal(4, await service.Apply(new(Roster, updatedPlan.ApprovalToken)));

        Assert.Contains(api.Writes, x => x.Method == HttpMethod.Put && x.Resource == "agents/2/reactivate");
        Assert.Contains(api.Writes, x => x.Resource == "agents/3" &&
            x.Body.GetProperty("member_of").EnumerateArray().Select(g => g.GetInt64()).SequenceEqual([30L]));
        Assert.Contains(api.Writes, x => x.Method == HttpMethod.Delete && x.Resource == "agents/4");
        Assert.Contains(api.Writes, x => x.Method == HttpMethod.Delete && x.Resource == "agents/5");

        var audit = await db.AccessAuditEntries.OrderBy(x => x.AgentId).ToListAsync();
        Assert.Equal([2L, 3L, 4L, 5L], audit.Select(x => x.AgentId));
        Assert.Equal("Missing from roster", audit[^1].Reason);
        Assert.False(audit[^1].Active);
        Assert.All(audit, x => Assert.NotEqual(default, x.At));
    }

    [Fact]
    public async Task ApprovalIsVoidWhenCurrentAccessChangesEvenIfTheResultIsTheSame()
    {
        await using var db = await CreateDatabase();
        var api = CreateApi();
        var service = new Reconciliation(api, db);
        var plan = await service.Preview(Roster);

        api.Agents[2] = api.Agents[2] with { MemberOf = [20] };

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.Apply(new(Roster, plan.ApprovalToken)));
        Assert.Empty(api.Writes);
    }

    [Theory]
    [InlineData("email,active,groups\n")]
    [InlineData("email,active,groups\nalex@example.test,true,10\n")]
    public async Task EmptyOrTruncatedRosterIsRejected(string roster)
    {
        await using var db = await CreateDatabase();
        await Assert.ThrowsAsync<ArgumentException>(() => new Reconciliation(CreateApi(), db).Preview(roster));
    }

    [Fact]
    public async Task InterruptedChangeLeavesPendingAuditEntry()
    {
        await using var db = await CreateDatabase();
        var api = CreateApi();
        api.OnWrite = write =>
        {
            if (write.Resource == "agents/2")
            {
                throw new HttpRequestException("Membership update failed");
            }
        };
        var service = new Reconciliation(api, db);
        var plan = await service.Preview(Roster);

        await Assert.ThrowsAsync<HttpRequestException>(() => service.Apply(new(Roster, plan.ApprovalToken)));

        db.ChangeTracker.Clear();
        var audit = await db.AccessAuditEntries.OrderBy(x => x.AgentId).ToListAsync();
        Assert.Equal(["Membership mismatch", "Pending: Membership mismatch"], audit.Select(x => x.Reason));
    }

    private static RecordingApi CreateApi()
    {
        var api = new RecordingApi();
        api.Agents.AddRange([
            new Agent(1, "Alex", null, "alex@example.test", true, [10]),
            new Agent(2, "Jamie", null, "jamie@example.test", false, []),
            new Agent(3, "Morgan", null, "morgan@example.test", true, [10, 20]),
            new Agent(4, "Taylor", null, "taylor@example.test", true, [20]),
            new Agent(5, "Sam", null, "sam@example.test", true, [20])
        ]);
        return api;
    }

    private static async Task<HubDb> CreateDatabase()
    {
        var db = new HubDb(new DbContextOptionsBuilder<HubDb>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.MigrateAsync();
        return db;
    }
}
