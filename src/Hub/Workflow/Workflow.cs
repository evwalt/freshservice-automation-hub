using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Hub;

public sealed class Workflow(HubDb db, IFreshservice api, IConfiguration config)
{
    private static readonly SemaphoreSlim Gate = new(1);
    public bool Authorized(string supplied)
    {
        var secret = config["Webhook:Secret"];
        return !string.IsNullOrEmpty(secret) && CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(secret)), SHA256.HashData(Encoding.UTF8.GetBytes(supplied)));
    }
    public async Task<int> Handle(WorkflowEvent ev, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(ev.EventId) || ev.EventId.Length > 150 || ev.TicketId <= 0)
        {
            throw new ArgumentException("Invalid event");
        }
        await Gate.WaitAsync(ct);
        try
        {
            if (await db.WebhookEvents.AnyAsync(x => x.Id == ev.EventId && x.Step == "", ct))
            {
                return 0;
            }
            var count = 0;
            if (ev.Subcategory.Equals("Onboarding", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var group in new[] { "Access", "Equipment", "Accounts" })
                {
                    if (await db.WebhookEvents.AnyAsync(x => x.Id == ev.EventId && x.Step == group, ct))
                    {
                        continue;
                    }
                    var groupId = config.GetValue<long>($"Onboarding:{group}");
                    await api.CreateTask(ev.TicketId, $"Provision {group.ToLowerInvariant()}", groupId, ct);
                    db.WebhookEvents.Add(new WebhookEvent { Id = ev.EventId, Step = group, ProcessedAt = DateTime.UtcNow });
                    await db.SaveChangesAsync(ct);
                    count++;
                }
            }
            else if (config.GetValue<long?>($"Routing:{ev.Category}:{ev.Subcategory}") is long groupId)
            {
                await api.Write<Ticket>(HttpMethod.Put, $"tickets/{ev.TicketId}", new { group_id = groupId }, "ticket", ct);
                count++;
            }
            db.WebhookEvents.Add(new WebhookEvent { Id = ev.EventId, ProcessedAt = DateTime.UtcNow });
            await db.SaveChangesAsync(ct);
            return count;
        }
        finally
        {
            Gate.Release();
        }
    }
}
