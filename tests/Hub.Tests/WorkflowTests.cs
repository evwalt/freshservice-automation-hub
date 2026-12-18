using Hub;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

public class WorkflowTests
{
    [Fact]
    public async Task OnboardingIsRoutedOnce()
    {
        await using var db = new HubDb(new DbContextOptionsBuilder<HubDb>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        var api = new RecordingApi();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
            ["Webhook:Secret"]="secret", ["Onboarding:Access"]="10", ["Onboarding:Equipment"]="20", ["Onboarding:Accounts"]="30", ["Routing:Hardware:Laptop"]="20" }).Build();
        var workflow = new Workflow(db,api,config);
        Assert.False(workflow.Authorized("wrong"));
        Assert.True(workflow.Authorized("secret"));
        var ev = new WorkflowEvent("event-1",101,"Service Request","Onboarding");
        Assert.Equal(3, await workflow.Handle(ev));
        Assert.Equal(0, await workflow.Handle(ev));
        Assert.Equal(3, api.Writes.Count);
        Assert.Equal(1, await workflow.Handle(new WorkflowEvent("route-1",101,"Hardware","Laptop")));
        Assert.Equal(0, await workflow.Handle(new WorkflowEvent("route-1",101,"Hardware","Laptop")));
        Assert.Equal(4, api.Writes.Count);
    }
}
public sealed class RecordingApi : IFreshservice
{
    public List<object> Writes { get; } = [];
    public List<Agent> Agents { get; } = [];
    public Task<List<T>> List<T>(string resource, DateTime? since = null, CancellationToken ct = default) => Task.FromResult(resource == "agents" ? Agents.Cast<T>().ToList() : new List<T>());
    public Task<T> Write<T>(HttpMethod method, string resource, object body, string envelope, CancellationToken ct = default) { Writes.Add(body); return Task.FromResult(default(T)!); }
}
