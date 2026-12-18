using System.Net.Http.Json;
using Hub;
using Xunit;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;

public class ClientTests
{
    [Fact]
    public async Task PaginationRetryAndAuthentication()
    {
        var calls = 0;
        var handler = new Handler(req =>
        {
            Assert.Equal("Basic dGVzdDpY", req.Headers.Authorization!.ToString());
            calls++;
            if (calls == 1) { var r = new HttpResponseMessage(HttpStatusCode.TooManyRequests); r.Headers.RetryAfter = new(TimeSpan.Zero); return r; }
            var count = calls == 2 ? 100 : 1;
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(new { groups = Enumerable.Range(1,count).Select(i => new { id = i, name = "Group" }) }) };
        });
        var client = new FreshserviceClient(new HttpClient(handler){BaseAddress=new Uri("http://local/api/v2/")}, new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Freshservice:ApiKey"]="test" }).Build());
        Assert.Equal(101, (await client.List<Group>("groups")).Count);
        Assert.Equal(3, calls);
    }

    [Fact]
    public async Task ErrorMapping()
    {
        var client = new FreshserviceClient(new HttpClient(new Handler(_ => new(HttpStatusCode.Forbidden))){BaseAddress=new Uri("http://local/")}, new ConfigurationBuilder().Build());
        Assert.Equal(HttpStatusCode.Forbidden, (await Assert.ThrowsAsync<FreshserviceException>(() => client.List<Group>("groups"))).Status);
    }

    [Fact]
    public async Task DatabaseMigration()
    {
        var sql = Environment.GetEnvironmentVariable("TEST_SQLSERVER");
        var options = new DbContextOptionsBuilder<HubDb>();
        var file = Path.Combine(Path.GetTempPath(), Guid.NewGuid()+".db");
        if (sql == null) options.UseSqlite("Data Source="+file);
        else options.UseSqlServer(sql+";Database=Hub_"+Guid.NewGuid().ToString("N"));
        options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
        await using var db = new HubDb(options.Options);
        try {
            await db.Database.MigrateAsync();
            db.Snapshots.Add(new Snapshot { Resource="tickets", Id=1, Json="{}", UpdatedAt=DateTime.UtcNow, DueBy=DateTime.UtcNow.AddDays(-1), Status=2 });
            await db.SaveChangesAsync();
            Assert.Single(await db.Snapshots.ToListAsync());
            if (sql != null) {
                Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM dbo.SlaBreach").SingleAsync());
                Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM dbo.TicketAging").SingleAsync());
                Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM dbo.AssetWarranty").SingleAsync());
                await db.Database.ExecuteSqlRawAsync("EXEC dbo.SlaMetrics 1, '2026-01-01', '2027-01-01'");
            }
        } finally { await db.Database.EnsureDeletedAsync(); }
    }

    private sealed class Handler(Func<HttpRequestMessage,HttpResponseMessage> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct) => Task.FromResult(send(request));
    }
}
