using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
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
        Assert.Equal(["", "Access", "Accounts", "Equipment", "Started"], steps);
    }

    [Fact]
    public async Task RetryAfterLostResponseReusesTheTaskFreshserviceAlreadyCreated()
    {
        using var host = new WorkflowHost();
        using var scope = host.Services.CreateScope();
        var workflow = scope.ServiceProvider.GetRequiredService<Workflow>();
        var ev = new WorkflowEvent("onboarding-2", 101, "Service Request", "Onboarding");
        var failed = false;
        host.Api.OnWrite = write =>
        {
            host.Api.Tasks.Add(new TicketTask(host.Api.Tasks.Count + 1, write.Body.GetProperty("title").GetString()!,
                write.Body.GetProperty("group_id").GetInt64(), 1, write.Body.GetProperty("description").GetString()));
            if (!failed && host.Api.Tasks.Count == 2)
            {
                failed = true;
                throw new HttpRequestException("Response lost");
            }
        };

        await Assert.ThrowsAsync<HttpRequestException>(() => workflow.Handle(ev));
        Assert.Equal(1, await workflow.Handle(ev));
        Assert.Equal(["Provision access", "Provision equipment", "Provision accounts"], host.Api.Tasks.Select(x => x.Title));
    }

    [Theory]
    [InlineData("GET", "/")]
    [InlineData("GET", "/cab")]
    [InlineData("GET", "/openapi/v1.json")]
    [InlineData("GET", "/_framework/blazor.web.js")]
    [InlineData("GET", "/api/tickets")]
    [InlineData("GET", "/api/reports/sla/csv")]
    [InlineData("POST", "/api/sync")]
    [InlineData("POST", "/api/access/preview")]
    [InlineData("POST", "/api/access/apply")]
    public async Task OperatorRoutesRequireCredentials(string method, string path)
    {
        using var host = new WorkflowHost();
        using var http = host.CreateClient();
        async Task<HttpStatusCode> Send()
        {
            using var request = new HttpRequestMessage(new(method), path);
            if (method == "POST")
            {
                request.Content = JsonContent.Create(new AccessRequest("email,active,groups\n", null));
            }
            using var response = await http.SendAsync(request);
            return response.StatusCode;
        }

        Assert.Equal(HttpStatusCode.Unauthorized, await Send());
        http.DefaultRequestHeaders.Authorization = Basic("operator", "wrong");
        Assert.Equal(HttpStatusCode.Unauthorized, await Send());
        Assert.Empty(host.Api.Writes);
        http.DefaultRequestHeaders.Authorization = Basic("operator", "test-password");
        Assert.DoesNotContain(await Send(), new[] { HttpStatusCode.Unauthorized, HttpStatusCode.NotFound });
    }

    [Fact]
    public async Task InvalidRequestsReturnClientErrors()
    {
        using var host = new WorkflowHost();
        using var http = host.CreateClient();
        http.DefaultRequestHeaders.Authorization = Basic("operator", "test-password");
        http.DefaultRequestHeaders.Add("X-Webhook-Secret", "test-secret");

        using var health = await http.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        using var report = await http.GetAsync("/api/reports/unknown");
        Assert.Equal(HttpStatusCode.NotFound, report.StatusCode);
        using var export = await http.GetAsync("/api/reports/unknown/csv");
        Assert.Equal(HttpStatusCode.NotFound, export.StatusCode);
        using var webhook = await http.PostAsJsonAsync("/api/webhook", new { eventId = "x", ticketId = 1 });
        Assert.Equal(HttpStatusCode.BadRequest, webhook.StatusCode);
        foreach (var roster in new[] { null, "nope", "email,active,groups\n", "email,active,groups\na@example.test,maybe,", "email,active,groups\na@example.test,true,x" })
        {
            using var preview = await http.PostAsJsonAsync("/api/access/preview", new { roster });
            Assert.Equal(HttpStatusCode.BadRequest, preview.StatusCode);
        }
        http.DefaultRequestHeaders.Add("Sec-Fetch-Site", "cross-site");
        using var crossSite = await http.PostAsync("/api/sync", null);
        Assert.Equal(HttpStatusCode.Forbidden, crossSite.StatusCode);
    }

    private static AuthenticationHeaderValue Basic(string user, string password) =>
        new("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}")));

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
                    ["Operator:Username"] = "operator",
                    ["Operator:Password"] = "test-password",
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
