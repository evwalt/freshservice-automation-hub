using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hub;

public record Ticket(long Id, string Subject, int Status, int Priority, long? GroupId, string? Category, string? SubCategory, DateTime CreatedAt, DateTime UpdatedAt, DateTime? DueBy, DateTime? FrDueBy, TicketStats? Stats, string? Type = null);
public record TicketStats(DateTime? FirstRespondedAt);
public record Change(long Id, string Subject, int Status, int Risk, int Impact, DateTime? PlannedStartDate, DateTime? PlannedEndDate, DateTime UpdatedAt, Dictionary<string, JsonElement>? CustomFields);
public record Asset(long Id, long DisplayId, string Name, long? UserId, DateTime UpdatedAt, Dictionary<string, JsonElement>? TypeFields);
public record Agent(long Id, string FirstName, string? LastName, string Email, bool Active, long[]? MemberOf);
public record Group(long Id, string Name);
public record Requester(long Id, string FirstName, string? LastName, string PrimaryEmail);
public record TicketTask(long Id, string Title, long? GroupId, int Status);
public sealed class FreshserviceException(HttpStatusCode status, string body) : Exception($"Freshservice returned {(int)status}: {body}") { public HttpStatusCode Status { get; } = status; }

public interface IFreshservice
{
    Task<List<T>> List<T>(string resource, DateTime? since = null, CancellationToken ct = default);
    Task<T> Write<T>(HttpMethod method, string resource, object body, string envelope, CancellationToken ct = default);
}

public sealed class FreshserviceClient(HttpClient http, IConfiguration config) : IFreshservice
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
    private async Task<JsonDocument> Send(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{config["Freshservice:ApiKey"]}:X")));
            if (body != null) request.Content = JsonContent.Create(body, options: Json);
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt < 4)
            {
                var delay = response.Headers.RetryAfter?.Delta ?? (response.Headers.RetryAfter?.Date - DateTimeOffset.UtcNow) ?? TimeSpan.FromSeconds(Math.Pow(2, attempt));
                await Task.Delay(delay < TimeSpan.Zero ? TimeSpan.Zero : delay, ct);
                continue;
            }
            var content = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode) throw new FreshserviceException(response.StatusCode, content);
            return JsonDocument.Parse(string.IsNullOrEmpty(content) ? "{}" : content);
        }
    }

    public async Task<List<T>> List<T>(string resource, DateTime? since = null, CancellationToken ct = default)
    {
        var values = new List<T>();
        for (var page = 1; ; page++)
        {
            var filter = since.HasValue ? $"&updated_since={Uri.EscapeDataString(since.Value.ToString("O"))}" : "";
            using var response = await Send(HttpMethod.Get, $"{resource}?page={page}&per_page=100{filter}", null, ct);
            var batch = response.RootElement.GetProperty(resource).Deserialize<List<T>>(Json)!;
            values.AddRange(batch);
            if (batch.Count < 100) return values;
        }
    }

    public async Task<T> Write<T>(HttpMethod method, string resource, object body, string envelope, CancellationToken ct = default)
    {
        using var response = await Send(method, resource, body, ct);
        return response.RootElement.GetProperty(envelope).Deserialize<T>(Json)!;
    }
}
