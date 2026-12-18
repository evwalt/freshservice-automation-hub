using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Hub;
using Microsoft.Extensions.Configuration;
using Xunit;

public class ClientTests
{
    [Fact]
    public async Task PaginationRequestsSuccessivePagesWithoutRepeatingItems()
    {
        var pages = new List<string>();
        var client = CreateClient(request =>
        {
            var query = request.RequestUri!.Query;
            pages.Add(query);
            if (pages.Count == 1)
            {
                return GroupsResponse(Enumerable.Range(1, 100));
            }
            return GroupsResponse([101, 102]);
        });

        var groups = await client.List<Group>("groups");

        Assert.Equal(Enumerable.Range(1, 102).Select(id => (long)id), groups.Select(x => x.Id));
        Assert.Equal(["?page=1&per_page=100", "?page=2&per_page=100"], pages);
    }

    [Fact]
    public async Task RateLimitHonorsRetryAfterBeforeRetrying()
    {
        var calls = 0;
        var clock = Stopwatch.StartNew();
        TimeSpan retryDelay = default;
        var client = CreateClient(_ =>
        {
            calls++;
            if (calls == 1)
            {
                var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
                response.Headers.RetryAfter = new(TimeSpan.FromSeconds(1));
                return response;
            }
            retryDelay = clock.Elapsed;
            return GroupsResponse([1]);
        });

        Assert.Single(await client.List<Group>("groups"));
        Assert.Equal(2, calls);
        Assert.True(retryDelay >= TimeSpan.FromMilliseconds(950), $"Retry occurred after {retryDelay}.");
    }

    [Fact]
    public async Task ApiKeyUsesBasicAuthenticationWithPlaceholderPassword()
    {
        var client = CreateClient(request =>
        {
            Assert.Equal("Basic", request.Headers.Authorization!.Scheme);
            Assert.Equal("dGVzdDpY", request.Headers.Authorization.Parameter);
            return GroupsResponse([1]);
        });

        await client.List<Group>("groups");
    }

    [Fact]
    public async Task ForbiddenResponseMapsStatusAndBodyToFreshserviceException()
    {
        var client = CreateClient(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)
        {
            Content = new StringContent("Access denied")
        });

        var error = await Assert.ThrowsAsync<FreshserviceException>(() => client.List<Group>("groups"));

        Assert.Equal(HttpStatusCode.Forbidden, error.Status);
        Assert.Contains("Access denied", error.Message);
    }

    private static FreshserviceClient CreateClient(Func<HttpRequestMessage, HttpResponseMessage> handler)
    {
        var http = new HttpClient(new Handler(handler))
        {
            BaseAddress = new Uri("http://local/api/v2/")
        };
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Freshservice:ApiKey"] = "test" }).Build();
        return new FreshserviceClient(http, config);
    }

    private static HttpResponseMessage GroupsResponse(IEnumerable<int> ids)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                groups = ids.Select(id => new { id, name = $"Group {id}" })
            })
        };
    }

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken ct)
        {
            return Task.FromResult(send(request));
        }
    }
}
