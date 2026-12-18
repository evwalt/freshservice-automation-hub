using System.Security.Cryptography;
using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace Hub;

public sealed class Reconciliation(IFreshservice api, HubDb db)
{
    public async Task<AccessPlan> Preview(string csv)
    {
        using var parser = new TextFieldParser(new StringReader(csv));
        parser.SetDelimiters(",");
        var header = parser.ReadFields();
        if (header is null || !header.SequenceEqual(new[] { "email", "active", "groups" }))
        {
            throw new ArgumentException("Expected email,active,groups header");
        }
        var roster = new Dictionary<string, (bool Active, long[] Groups)>(StringComparer.OrdinalIgnoreCase);
        while (!parser.EndOfData)
        {
            var row = parser.ReadFields()!;
            if (row.Length != 3)
            {
                throw new ArgumentException("Invalid roster row");
            }
            roster.Add(row[0], (bool.Parse(row[1]), row[2].Split(';', StringSplitOptions.RemoveEmptyEntries).Select(long.Parse).Distinct().Order().ToArray()));
        }
        var changes = new List<AccessChange>();
        foreach (var agent in (await api.List<Agent>("agents")).OrderBy(x => x.Id))
        {
            var exists = roster.TryGetValue(agent.Email, out var entry);
            var active = exists && entry.Active;
            var groups = active ? entry.Groups : [];
            if (agent.Active != active || !(agent.MemberOf ?? []).Order().SequenceEqual(groups))
            {
                var reason = !exists ? "Missing from roster" : !active ? "Inactive roster entry" : "Membership mismatch";
                changes.Add(new AccessChange(agent.Id, agent.Email, active, groups, reason));
            }
        }
        var token = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(System.Text.Json.JsonSerializer.Serialize(changes))));
        return new(token, changes);
    }

    public async Task<int> Apply(AccessRequest request)
    {
        var plan = await Preview(request.Roster);
        if (plan.ApprovalToken != request.ApprovalToken)
        {
            throw new InvalidOperationException("Approval does not match current changes");
        }
        foreach (var change in plan.Changes)
        {
            if (change.Active)
            {
                var current = (await api.List<Agent>("agents")).Single(x => x.Id == change.AgentId);
                if (!current.Active)
                {
                    await api.Write<Agent>(HttpMethod.Put, $"agents/{change.AgentId}/reactivate", new { }, "agent");
                }
            }
            await api.Write<Agent>(HttpMethod.Put, $"agents/{change.AgentId}", new { member_of = change.Groups }, "agent");
            if (!change.Active)
            {
                await api.Write<Agent>(HttpMethod.Delete, $"agents/{change.AgentId}", new { }, "agent");
            }
            db.AccessAuditEntries.Add(new AccessAuditEntry
            {
                At = DateTime.UtcNow,
                AgentId = change.AgentId,
                Email = change.Email,
                Active = change.Active,
                Groups = string.Join(';', change.Groups),
                Reason = change.Reason
            });
            await db.SaveChangesAsync();
        }
        return plan.Changes.Count;
    }
}
