using System.Text.Json;
using Hub;

internal sealed class RecordingApi : IFreshservice
{
    public List<RecordedWrite> Writes { get; } = [];
    public List<(string Resource, DateTime? Since)> Reads { get; } = [];
    public List<Agent> Agents { get; } = [];
    public List<Group> Groups { get; } = [];
    public List<Requester> Requesters { get; } = [];
    public List<Ticket> Tickets { get; } = [];
    public List<Change> Changes { get; } = [];
    public List<Asset> Assets { get; } = [];
    public List<TicketTask> Tasks { get; } = [];
    public Action<RecordedWrite>? OnWrite { get; set; }

    public Task<List<T>> List<T>(string resource, DateTime? since = null, CancellationToken ct = default)
    {
        Reads.Add((resource, since));
        IEnumerable<object> values = resource switch
        {
            "agents" => Agents,
            "groups" => Groups,
            "requesters" => Requesters,
            "tickets" => Tickets.Where(x => !since.HasValue || x.UpdatedAt >= since),
            "changes" => Changes.Where(x => !since.HasValue || x.UpdatedAt >= since),
            "assets" => Assets.Where(x => !since.HasValue || x.UpdatedAt >= since),
            _ when resource.EndsWith("/tasks") => Tasks,
            _ => throw new ArgumentOutOfRangeException(nameof(resource), resource, "Unknown resource.")
        };
        return Task.FromResult(values.Cast<T>().ToList());
    }

    public Task<T> Get<T>(string resource, string envelope, CancellationToken ct = default) =>
        Task.FromResult((T)(object)Changes.Single(x => $"changes/{x.Id}" == resource));

    public Task<T> Write<T>(HttpMethod method, string resource, object body, string envelope,
        CancellationToken ct = default)
    {
        var write = new RecordedWrite(method, resource, JsonSerializer.SerializeToElement(body, FreshserviceClient.Json));
        Writes.Add(write);
        OnWrite?.Invoke(write);
        return Task.FromResult(default(T)!);
    }

    internal sealed record RecordedWrite(HttpMethod Method, string Resource, JsonElement Body);
}
