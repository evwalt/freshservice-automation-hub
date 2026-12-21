using System.Text.Json.Nodes;

var builder = WebApplication.CreateSlimBuilder(args);
var app = builder.Build();
var data = new Dictionary<string, JsonArray>();
data["tickets"] = JsonNode.Parse("""
[
    {
        "id": 101,
        "subject": "New hire provisioning",
        "status": 2,
        "priority": 2,
        "group_id": 10,
        "category": "Service Request",
        "sub_category": "Onboarding",
        "type": "Service Request",
        "created_at": "2026-12-01T08:00:00Z",
        "updated_at": "2026-12-01T08:00:00Z",
        "due_by": "2026-12-02T08:00:00Z",
        "stats": {
            "first_responded_at": "2026-12-01T08:15:00Z"
        }
    }
]
""")!.AsArray();
data["changes"] = JsonNode.Parse("""
[
    {
        "id": 201,
        "subject": "Upgrade filing portal",
        "status": 1,
        "risk": 3,
        "impact": 2,
        "approval_status": 1,
        "planned_start_date": "2027-02-01T08:00:00Z",
        "planned_end_date": "2027-02-01T10:00:00Z",
        "updated_at": "2026-12-01T08:00:00Z",
        "custom_fields": {
            "approval_status": "Pending"
        }
    }
]
""")!.AsArray();
data["assets"] = JsonNode.Parse("""
[
    {
        "id": 301,
        "display_id": 301,
        "name": "Laptop 301",
        "user_id": 401,
        "updated_at": "2026-12-01T08:00:00Z",
        "type_fields": {
            "warranty_expiry_date_25": "2027-04-01"
        }
    }
]
""")!.AsArray();
data["agents"] = JsonNode.Parse("""
[
    {
        "id": 401,
        "first_name": "Alex",
        "last_name": "Chen",
        "email": "alex@example.test",
        "active": true,
        "member_of": [
            10
        ]
    },
    {
        "id": 402,
        "first_name": "Sam",
        "email": "sam@example.test",
        "active": true,
        "member_of": [
            20
        ]
    }
]
""")!.AsArray();
data["groups"] = JsonNode.Parse("""
[
    {
        "id": 10,
        "name": "Access"
    },
    {
        "id": 20,
        "name": "Equipment"
    },
    {
        "id": 30,
        "name": "Accounts"
    }
]
""")!.AsArray();
data["requesters"] = JsonNode.Parse("""
[
    {
        "id": 501,
        "first_name": "Jamie",
        "primary_email": "jamie@example.test"
    }
]
""")!.AsArray();
var tasks = new Dictionary<long, JsonArray>();
var gate = new object();
app.MapGet("/health", () => Results.Ok());
app.MapGet("/api/v2/{resource}", (string resource, int? page, int? per_page, DateTime? updated_since, string? order_by, string? order_type) =>
{
    lock (gate)
    {
        if (!data.TryGetValue(resource, out var rows))
        {
            return Results.NotFound();
        }
        var size = per_page ?? 30;
        var filtered = rows.Where(x => !updated_since.HasValue || x?["updated_at"] == null || DateTime.Parse(x["updated_at"]!.ToString()).ToUniversalTime() >= updated_since.Value.ToUniversalTime())
            .AsEnumerable();
        if (order_by == "updated_at" && order_type == "desc")
            filtered = filtered.OrderByDescending(x => x?["updated_at"]?.ToString());
        var result = filtered.Skip(((page ?? 1) - 1) * size).Take(size).Select(x => x!.DeepClone()).ToArray();
        return Results.Json(new Dictionary<string, object> { [resource] = result });
    }
});
app.MapGet("/api/v2/changes/{id:long}", (long id) =>
{
    lock (gate)
    {
        var change = data["changes"].FirstOrDefault(x => (long?)x!["id"] == id)?.DeepClone();
        if (change == null)
        {
            return Results.NotFound();
        }
        change["planning_fields"] = new JsonObject
        {
            ["backout_plan"] = new JsonObject
            {
                ["description"] = "<div>Restore prior package</div>",
                ["description_text"] = "Restore prior package"
            }
        };
        return Results.Json(new { change });
    }
});
app.MapPut("/api/v2/{resource}/{id:long}", (string resource, long id, JsonObject update) =>
{
    lock (gate)
    {
        if (!data.TryGetValue(resource, out var rows))
        {
            return Results.NotFound();
        }
        var row = rows.FirstOrDefault(x => (long?)x!["id"] == id || (long?)x["display_id"] == id);
        if (row == null)
        {
            return Results.NotFound();
        }
        foreach (var field in update) row[field.Key] = field.Value?.DeepClone();
        if (row["updated_at"] != null)
        {
            row["updated_at"] = DateTime.UtcNow;
        }
        return Results.Json(new Dictionary<string, object> { [resource.TrimEnd('s')] = row.DeepClone() });
    }
});
app.MapDelete("/api/v2/agents/{id:long}", (long id) =>
{
    lock (gate)
    {
        var agent = data["agents"].FirstOrDefault(x => (long?)x!["id"] == id);
        if (agent == null)
        {
            return Results.NotFound();
        }
        agent["active"] = false;
        return Results.Json(new { agent = agent.DeepClone() });
    }
});
app.MapPut("/api/v2/agents/{id:long}/reactivate", (long id) =>
{
    lock (gate)
    {
        var agent = data["agents"].FirstOrDefault(x => (long?)x!["id"] == id);
        if (agent == null)
        {
            return Results.NotFound();
        }
        agent["active"] = true;
        return Results.Json(new { agent = agent.DeepClone() });
    }
});
app.MapPost("/api/v2/tickets/{id:long}/tasks", (long id, JsonObject body) =>
{
    lock (gate)
    {
        if (!tasks.TryGetValue(id, out var rows))
        {
            tasks[id] = rows = new JsonArray();
        }
        body["id"] = rows.Count + 1;
        rows.Add(body.DeepClone());
        return Results.Json(new { task = body });
    }
});
IResult NewTicket(JsonObject body, string type, string envelope)
{
    lock (gate)
    {
        body["id"] = data["tickets"].Max(x => (long)x!["id"]!) + 1;
        body["type"] = type;
        body["status"] ??= 2;
        body["priority"] ??= 2;
        body["subject"] ??= "Service catalog request";
        body["created_at"] = DateTime.UtcNow;
        body["updated_at"] = DateTime.UtcNow;
        data["tickets"].Add(body.DeepClone());
        return Results.Json(new Dictionary<string, object> { [envelope] = body });
    }
}
app.MapPost("/api/v2/service_catalog/items/{id:long}/place_request", (long id, JsonObject body) => NewTicket(body, "Service Request", "service_request"));
app.MapPost("/api/v2/tickets/{id:long}/create_child_ticket", (long id, JsonObject body) =>
{
    body["parent_ticket_id"] = id;
    return NewTicket(body, "Incident", "ticket");
});
app.MapGet("/api/v2/tickets/{id:long}/tasks", (long id) =>
{
    lock (gate)
    {
        return Results.Json(new { tasks = tasks.GetValueOrDefault(id)?.DeepClone() ?? new JsonArray() });
    }
});
app.Run();
