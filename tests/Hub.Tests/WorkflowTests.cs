using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hub;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Xunit;

public class WorkflowTests
{
    [Fact]
    public async Task WebhookRejectsMissingAndInvalidSecretsBeforeCallingFreshservice()
    {
        using var host = new WorkflowHost();
        using var http = host.CreateClient();
        var ev = new WorkflowEvent("unauthorized", 101, "Service Request", "Onboarding");

        using var missing = await http.PostAsJsonAsync("/api/webhook", ev);
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);

        http.DefaultRequestHeaders.Add("X-Webhook-Secret", "incorrect-secret");
        using var invalid = await http.PostAsJsonAsync("/api/webhook", ev);
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);
        Assert.Empty(host.Api.Writes);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HubDb>();
        Assert.Equal(0, await db.WebhookEvents.CountAsync());
    }

    [Fact]
    public async Task OnboardingFansOutToThreeConfiguredGroupsAndRejectsReplay()
    {
        using var host = new WorkflowHost();
        using var http = host.CreateClient();
        http.DefaultRequestHeaders.Add("X-Webhook-Secret", "test-secret");
        var ev = new WorkflowEvent("onboarding-1", 101, "Service Request", "Onboarding");

        Assert.Equal(3, await Post(http, ev));
        Assert.Equal(0, await Post(http, ev));

        Assert.Equal(
            ["Provision access", "Provision equipment", "Provision accounts"],
            host.Api.Writes.Select(x => x.Body.GetProperty("title").GetString()));
        Assert.Equal([10L, 20L, 30L], host.Api.Writes.Select(x => x.Body.GetProperty("group_id").GetInt64()));
        Assert.All(host.Api.Writes, call =>
        {
            Assert.Equal(HttpMethod.Post, call.Method);
            Assert.Equal("tickets/101/tasks", call.Resource);
        });

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HubDb>();
        var steps = await db.WebhookEvents.Where(x => x.Id == ev.EventId)
            .Select(x => x.Step).OrderBy(x => x).ToListAsync();
        Assert.Equal(["", "Access", "Accounts", "Equipment"], steps);
    }

    [Fact]
    public async Task CategoryRulesRouteMatchingTicketAndLeaveUnmatchedTicketAlone()
    {
        using var host = new WorkflowHost();
        using var http = host.CreateClient();
        http.DefaultRequestHeaders.Add("X-Webhook-Secret", "test-secret");

        Assert.Equal(1, await Post(http, new("route-1", 101, "Hardware", "Laptop")));
        Assert.Equal(0, await Post(http, new("route-1", 101, "Hardware", "Laptop")));
        Assert.Equal(0, await Post(http, new("route-2", 102, "Hardware", "Unknown")));

        var write = Assert.Single(host.Api.Writes);
        Assert.Equal(HttpMethod.Put, write.Method);
        Assert.Equal("tickets/101", write.Resource);
        Assert.Equal(20, write.Body.GetProperty("group_id").GetInt64());
    }

    private static async Task<int> Post(HttpClient client, WorkflowEvent ev)
    {
        using var response = await client.PostAsJsonAsync("/api/webhook", ev);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("created").GetInt32();
    }

    private sealed class WorkflowHost : WebApplicationFactory<Program>
    {
        private readonly string databasePath = Path.Combine(Path.GetTempPath(), $"hub-test-{Guid.NewGuid():N}.db");
        public RecordingApi Api { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:SqlServer"] = "",
                    ["ConnectionStrings:Sqlite"] = $"Data Source={databasePath}",
                    ["Webhook:Secret"] = "test-secret",
                    ["Onboarding:Access"] = "10",
                    ["Onboarding:Equipment"] = "20",
                    ["Onboarding:Accounts"] = "30",
                    ["Routing:Hardware:Laptop"] = "20"
                });
            });
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IFreshservice>();
                services.AddSingleton<IFreshservice>(Api);
                var worker = services.Single(x =>
                    x.ServiceType == typeof(IHostedService) && x.ImplementationType == typeof(SyncWorker));
                services.Remove(worker);
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                File.Delete(databasePath);
            }
        }
    }
}
