using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Hub;

public sealed class Services(HubDb db, IFreshservice api) :
    ITicketService, IChangeService, IAssetService, IAccessService, ISyncService
{
    private static readonly SemaphoreSlim SyncGate = new(1);

    public Task<List<Ticket>> Tickets(CancellationToken ct = default) => db.Tickets.AsNoTracking()
        .Select(x => new Ticket(x.Id, x.Subject, x.Status, x.Priority, x.GroupId, x.Category,
            x.SubCategory, x.CreatedAt, x.UpdatedAt, x.DueBy, x.FrDueBy,
            new TicketStats(x.FirstRespondedAt, x.ResolvedAt), x.Type, null, x.RequesterId))
        .ToListAsync(ct);

    public async Task<List<Change>> Changes(CancellationToken ct = default)
    {
        var rows = await db.Changes.AsNoTracking().ToListAsync(ct);
        return rows.Select(x => new Change(x.Id, x.Subject, x.Status, x.Risk, x.Impact,
            x.PlannedStartDate, x.PlannedEndDate, x.UpdatedAt,
            new Dictionary<string, JsonElement>
            {
                ["approval_status"] = JsonSerializer.SerializeToElement(x.ApprovalDescription ?? "")
            }, x.ApprovalStatus,
            new Dictionary<string, JsonElement>
            {
                ["backout_plan"] = JsonSerializer.SerializeToElement(x.RollbackPlan ?? "")
            })).ToList();
    }

    public async Task<List<Asset>> Assets(CancellationToken ct = default)
    {
        var rows = await db.Assets.AsNoTracking().ToListAsync(ct);
        return rows.Select(x => new Asset(x.Id, x.DisplayId, x.Name, x.UserId, x.UpdatedAt,
            new Dictionary<string, JsonElement>
            {
                ["warranty_expiry"] = JsonSerializer.SerializeToElement(x.WarrantyExpires)
            })).ToList();
    }

    public async Task<List<Agent>> Agents(CancellationToken ct = default)
    {
        var rows = await db.Agents.AsNoTracking().Include(x => x.Memberships).ToListAsync(ct);
        return rows.Select(x => new Agent(x.Id, x.FirstName, x.LastName, x.Email, x.Active,
            x.Memberships.Select(m => m.GroupId).Order().ToArray())).ToList();
    }

    public Task<List<Group>> Groups(CancellationToken ct = default) => db.Groups.AsNoTracking()
        .Select(x => new Group(x.Id, x.Name)).ToListAsync(ct);

    public async Task Sync(CancellationToken ct = default)
    {
        await SyncGate.WaitAsync(ct);
        try
        {
            await SyncDirectory(ct);
            await Pull<Ticket, TicketEntity>("tickets", db.Tickets, x => x.Id, x => x.UpdatedAt, TicketRow, ct);
            await Pull<Change, ChangeEntity>("changes", db.Changes, x => x.Id, x => x.UpdatedAt, ChangeRow, ct);
            await Pull<Asset, AssetEntity>("assets", db.Assets, x => x.Id, x => x.UpdatedAt, AssetRow, ct);
        }
        finally
        {
            SyncGate.Release();
        }
    }

    private async Task SyncDirectory(CancellationToken ct)
    {
        foreach (var group in await api.List<Group>("groups", ct: ct))
        {
            var row = new GroupEntity { Id = group.Id, Name = group.Name };
            await Upsert(db.Groups, group.Id, row, ct);
        }
        foreach (var requester in await api.List<Requester>("requesters", ct: ct))
        {
            var row = new RequesterEntity
            {
                Id = requester.Id,
                FirstName = requester.FirstName,
                LastName = requester.LastName,
                PrimaryEmail = requester.PrimaryEmail
            };
            await Upsert(db.Requesters, requester.Id, row, ct);
        }
        foreach (var agent in await api.List<Agent>("agents", ct: ct))
        {
            var row = new AgentEntity
            {
                Id = agent.Id,
                FirstName = agent.FirstName,
                LastName = agent.LastName,
                Email = agent.Email,
                Active = agent.Active
            };
            var existing = await db.Agents.Include(x => x.Memberships).SingleOrDefaultAsync(x => x.Id == agent.Id, ct);
            if (existing is null)
            {
                db.Agents.Add(row);
                existing = row;
            }
            else
            {
                db.Entry(existing).CurrentValues.SetValues(row);
            }
            var desiredGroups = (agent.MemberOf ?? []).Distinct().ToHashSet();
            var oldGroups = existing.Memberships.Select(x => x.GroupId).ToHashSet();
            db.AgentGroupMemberships.RemoveRange(existing.Memberships.Where(x => !desiredGroups.Contains(x.GroupId)));
            foreach (var groupId in desiredGroups.Except(oldGroups))
            {
                await EnsureGroup(groupId, ct);
                existing.Memberships.Add(new AgentGroupMembership { AgentId = agent.Id, GroupId = groupId });
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task Pull<TSource, TEntity>(string resource, DbSet<TEntity> set,
        Func<TEntity, long> id, Func<TEntity, DateTime> updatedAt,
        Func<TSource, CancellationToken, Task<TEntity>> project, CancellationToken ct)
        where TEntity : class
    {
        var checkpoint = await db.SyncCheckpoints.FindAsync([resource], ct);
        // Re-read one second of boundary records to allow for timestamp precision and ties.
        var previous = checkpoint?.UpdatedSince;
        var since = previous.HasValue ? DateTime.SpecifyKind(previous.Value, DateTimeKind.Utc).AddSeconds(-1) : (DateTime?)null;
        var latest = previous;
        foreach (var item in await api.List<TSource>(resource, since, ct))
        {
            var row = await project(item, ct);
            var timestamp = updatedAt(row);
            var existing = await set.FindAsync([id(row)], ct);
            if (existing is null || updatedAt(existing) <= timestamp)
            {
                await Upsert(set, id(row), row, ct);
            }
            if (!latest.HasValue || timestamp > latest.Value)
            {
                latest = timestamp;
            }
        }
        if (latest.HasValue)
        {
            if (checkpoint is null)
            {
                db.SyncCheckpoints.Add(new SyncCheckpoint { Resource = resource, UpdatedSince = latest.Value });
            }
            else
            {
                checkpoint.UpdatedSince = latest.Value;
            }
        }
        // Persist the page data and its high-water mark atomically.
        await db.SaveChangesAsync(ct);
    }

    private async Task Upsert<TEntity>(DbSet<TEntity> set, long id, TEntity row, CancellationToken ct)
        where TEntity : class
    {
        var existing = await set.FindAsync([id], ct);
        if (existing is null)
        {
            set.Add(row);
        }
        else
        {
            db.Entry(existing).CurrentValues.SetValues(row);
        }
    }

    private async Task EnsureGroup(long groupId, CancellationToken ct)
    {
        if (await db.Groups.FindAsync([groupId], ct) is null)
        {
            db.Groups.Add(new GroupEntity { Id = groupId, Name = $"Group {groupId}" });
        }
    }

    private async Task<TicketEntity> TicketRow(Ticket ticket, CancellationToken ct)
    {
        // Historical tickets may reference groups and requesters absent from the current directory.
        if (ticket.GroupId.HasValue)
        {
            await EnsureGroup(ticket.GroupId.Value, ct);
        }
        if (ticket.RequesterId.HasValue && await db.Requesters.FindAsync([ticket.RequesterId.Value], ct) is null)
        {
            db.Requesters.Add(new RequesterEntity { Id = ticket.RequesterId.Value });
        }
        return new TicketEntity
        {
            Id = ticket.Id,
            Subject = ticket.Subject,
            Status = ticket.Status,
            Priority = ticket.Priority,
            GroupId = ticket.GroupId,
            RequesterId = ticket.RequesterId,
            Category = ticket.Category,
            SubCategory = ticket.SubCategory,
            Type = ticket.Type,
            CreatedAt = ticket.CreatedAt,
            UpdatedAt = ticket.UpdatedAt,
            DueBy = ticket.DueBy,
            FrDueBy = ticket.FrDueBy,
            FirstRespondedAt = ticket.Stats?.FirstRespondedAt,
            ResolvedAt = ticket.Stats?.ResolvedAt
        };
    }

    private async Task<ChangeEntity> ChangeRow(Change change, CancellationToken ct)
    {
        // Planning fields are read from the change itself because the list view may omit them.
        if (change.BackoutPlan is null && Cab.Pending(change.Status))
        {
            change = await api.Get<Change>($"changes/{change.Id}", "change", ct);
        }
        return new ChangeEntity
        {
            Id = change.Id,
            Subject = change.Subject,
            Status = change.Status,
            Risk = change.Risk,
            Impact = change.Impact,
            PlannedStartDate = change.PlannedStartDate,
            PlannedEndDate = change.PlannedEndDate,
            UpdatedAt = change.UpdatedAt,
            RollbackPlan = change.BackoutPlan,
            ApprovalStatus = change.ApprovalStatus,
            ApprovalDescription = change.CustomFields?.GetValueOrDefault("approval_status").ToString()
        };
    }

    private static Task<AssetEntity> AssetRow(Asset asset, CancellationToken ct) => Task.FromResult(new AssetEntity
    {
        Id = asset.Id,
        DisplayId = asset.DisplayId,
        Name = asset.Name,
        UserId = asset.UserId,
        UpdatedAt = asset.UpdatedAt,
        WarrantyExpires = Warranty(asset)
    });

    public static DateTime? Warranty(Asset asset) => asset.TypeFields?
        .Where(x => x.Key.StartsWith("warranty_expiry"))
        .Select(x => DateTime.TryParse(x.Value.ToString(), out var date) ? (DateTime?)date : null)
        .FirstOrDefault();
}
