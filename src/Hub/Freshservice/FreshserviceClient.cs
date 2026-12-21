using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Hub;

public sealed class FreshserviceClient(HttpClient http, IConfiguration config) : IFreshservice
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };
    private async Task<JsonDocument> Send(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{config["Freshservice:ApiKey"]}:X")));
            if (body != null)
            {
                request.Content = JsonContent.Create(body, options: Json);
            }
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt < 4)
            {
                var delay = response.Headers.RetryAfter?.Delta ?? (response.Headers.RetryAfter?.Date - DateTimeOffset.UtcNow) ?? TimeSpan.FromSeconds(Math.Pow(2, attempt));
                await Task.Delay(delay < TimeSpan.Zero ? TimeSpan.Zero : delay, ct);
                continue;
            }
            var content = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode)
            {
                throw new FreshserviceException(response.StatusCode, content);
            }
            return JsonDocument.Parse(string.IsNullOrEmpty(content) ? "{}" : content);
        }
    }

    public async Task<List<T>> List<T>(string resource, DateTime? since = null, CancellationToken ct = default)
    {
        var values = new List<T>();
        for (var page = 1; ; page++)
        {
            var cutoff = since ?? (resource == "tickets" ? DateTime.UnixEpoch : (DateTime?)null);
            var filter = cutoff.HasValue && (resource is "tickets" or "changes") ? $"&updated_since={Uri.EscapeDataString(cutoff.Value.ToString("O"))}" : "";
            if (resource == "tickets")
            {
                filter += "&include=stats";
            }
            if (resource == "assets")
            {
                filter += "&include=type_fields&order_by=updated_at&order_type=desc";
            }
            using var response = await Send(HttpMethod.Get, $"{resource}?page={page}&per_page=100{filter}", null, ct);
            var batch = response.RootElement.GetProperty(resource[(resource.LastIndexOf('/') + 1)..]).Deserialize<List<T>>(Json)!;
            if (resource == "assets" && since.HasValue)
            {
                var current = batch.Where(x => x is Asset asset && asset.UpdatedAt >= since.Value).ToList();
                values.AddRange(current);
                if (current.Count < batch.Count)
                {
                    return values;
                }
            }
            else
            {
                values.AddRange(batch);
            }
            if (batch.Count < 100)
            {
                return values;
            }
        }
    }

    public async Task<T> Get<T>(string resource, string envelope, CancellationToken ct = default)
    {
        using var response = await Send(HttpMethod.Get, resource, null, ct);
        return response.RootElement.GetProperty(envelope).Deserialize<T>(Json)!;
    }

    public async Task<T> Write<T>(HttpMethod method, string resource, object body, string envelope, CancellationToken ct = default)
    {
        using var response = await Send(method, resource, body, ct);
        return response.RootElement.GetProperty(envelope).Deserialize<T>(Json)!;
    }
}
