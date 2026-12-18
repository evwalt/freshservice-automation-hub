using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Hub;
public interface ITicketService { Task<List<Ticket>> Tickets(CancellationToken ct = default); }
public interface IChangeService { Task<List<Change>> Changes(CancellationToken ct = default); }
public interface IAssetService { Task<List<Asset>> Assets(CancellationToken ct = default); }
public interface IAccessService { Task<List<Agent>> Agents(CancellationToken ct = default); Task<List<Group>> Groups(CancellationToken ct = default); }
public interface ISyncService { Task Sync(CancellationToken ct = default); }

public sealed class Services(HubDb db, IFreshservice api) : ITicketService, IChangeService, IAssetService, IAccessService, ISyncService
{
    private async Task<List<T>> Read<T>(string resource, CancellationToken ct) =>
        (await db.Snapshots.AsNoTracking().Where(x => x.Resource == resource).ToListAsync(ct)).Select(x => JsonSerializer.Deserialize<T>(x.Json, FreshserviceClient.Json)!).ToList();
    public Task<List<Ticket>> Tickets(CancellationToken ct = default) => Read<Ticket>("tickets", ct);
    public Task<List<Change>> Changes(CancellationToken ct = default) => Read<Change>("changes", ct);
    public Task<List<Asset>> Assets(CancellationToken ct = default) => Read<Asset>("assets", ct);
    public Task<List<Agent>> Agents(CancellationToken ct = default) => Read<Agent>("agents", ct);
    public Task<List<Group>> Groups(CancellationToken ct = default) => Read<Group>("groups", ct);

    private static readonly SemaphoreSlim SyncGate = new(1);
    public async Task Sync(CancellationToken ct = default)
    {
        await SyncGate.WaitAsync(ct);
        try
        {
            await Pull<Ticket>("tickets", x => new Snapshot { Id=x.Id, UpdatedAt=x.UpdatedAt, Subject=x.Subject, GroupId=x.GroupId, Status=x.Status, CreatedAt=x.CreatedAt, DueBy=x.DueBy, FirstRespondedAt=x.Stats?.FirstRespondedAt }, true, ct);
            await Pull<Change>("changes", x => new Snapshot { Id=x.Id, UpdatedAt=x.UpdatedAt, Subject=x.Subject, Status=x.Status }, true, ct);
            await Pull<Asset>("assets", x => new Snapshot { Id=x.DisplayId, UpdatedAt=x.UpdatedAt, Subject=x.Name, WarrantyExpires=Warranty(x) }, true, ct);
            await Pull<Agent>("agents", x => new Snapshot { Id=x.Id, Subject=x.Email }, false, ct);
            await Pull<Group>("groups", x => new Snapshot { Id=x.Id, Subject=x.Name }, false, ct);
        }
        finally { SyncGate.Release(); }
    }
    public static DateTime? Warranty(Asset asset) => asset.TypeFields?.Where(x => x.Key.StartsWith("warranty_expiry")).Select(x => DateTime.TryParse(x.Value.ToString(), out var date) ? (DateTime?)date : null).FirstOrDefault();
    private async Task Pull<T>(string resource, Func<T, Snapshot> project, bool incremental, CancellationToken ct)
    {
        var since = incremental ? await db.Snapshots.Where(x => x.Resource == resource).MaxAsync(x => (DateTime?)x.UpdatedAt, ct) : null;
        foreach (var value in await api.List<T>(resource, since?.AddSeconds(-1), ct))
        {
            var snapshot = project(value);
            snapshot.Resource = resource;
            snapshot.Json = JsonSerializer.Serialize(value, FreshserviceClient.Json);
            var old = await db.Snapshots.FindAsync([resource, snapshot.Id], ct);
            if (old == null) db.Add(snapshot); else db.Entry(old).CurrentValues.SetValues(snapshot);
        }
        await db.SaveChangesAsync(ct);
    }
}

public sealed class SyncWorker(IServiceScopeFactory scopes, ILogger<SyncWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { using var scope = scopes.CreateScope(); await scope.ServiceProvider.GetRequiredService<ISyncService>().Sync(stoppingToken); }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested) { logger.LogError(ex, "Freshservice synchronization failed"); }
            await Task.Delay(TimeSpan.FromDays(1), stoppingToken);
        }
    }
}
