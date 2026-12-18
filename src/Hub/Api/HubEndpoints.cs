using System.Text;

namespace Hub;

public static class HubEndpoints
{
    public static void MapHubApi(this WebApplication app)
    {
        var api = app.MapGroup("/api");
        api.MapGet("/tickets", (ITicketService service, CancellationToken ct) => service.Tickets(ct));
        api.MapGet("/changes", (IChangeService service, CancellationToken ct) => service.Changes(ct));
        api.MapGet("/assets", (IAssetService service, CancellationToken ct) => service.Assets(ct));
        api.MapGet("/agents", (IAccessService service, CancellationToken ct) => service.Agents(ct));
        api.MapGet("/groups", (IAccessService service, CancellationToken ct) => service.Groups(ct));
        api.MapGet("/access/agents", (IAccessService service, CancellationToken ct) => service.Agents(ct));
        api.MapGet("/access/groups", (IAccessService service, CancellationToken ct) => service.Groups(ct));
        api.MapPost("/sync", async (ISyncService service, CancellationToken ct) =>
        {
            await service.Sync(ct);
            return Results.Ok();
        });
        api.MapPost("/webhook", HandleWebhook);
        api.MapPost("/access/preview", async (AccessRequest request, Reconciliation service) =>
            Results.Ok(await service.Preview(request.Roster)));
        api.MapPost("/access/apply", ApplyAccess);
        api.MapGet("/reports/{kind}", (string kind, long? group, IReportService service) => service.Get(kind, group));
        api.MapGet("/reports/{kind}/{format}", ExportReport);
        api.MapGet("/cab", (DateTime from, ICabService service) => service.Get(from));
        api.MapGet("/cab/{format}", ExportCab);
    }

    private static async Task<IResult> HandleWebhook(HttpRequest request, WorkflowEvent ev, Workflow workflow, CancellationToken ct)
    {
        if (!workflow.Authorized(request.Headers["X-Webhook-Secret"].ToString()))
        {
            return Results.Unauthorized();
        }
        if (string.IsNullOrWhiteSpace(ev.EventId) || ev.EventId.Length > 150 || ev.TicketId <= 0)
        {
            return Results.BadRequest();
        }
        return Results.Ok(new { created = await workflow.Handle(ev, ct) });
    }

    private static async Task<IResult> ApplyAccess(AccessRequest request, Reconciliation service)
    {
        try
        {
            return Results.Ok(new { applied = await service.Apply(request) });
        }
        catch (InvalidOperationException)
        {
            return Results.Conflict();
        }
    }

    private static async Task<IResult> ExportReport(string kind, string format, long? group, IReportService service)
    {
        var report = await service.Get(kind, group);
        return format switch
        {
            "xlsx" => Results.File(Reporting.Excel(report), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", kind + ".xlsx"),
            "csv" => Results.File(Reporting.Csv(report), "text/csv", kind + ".csv"),
            _ => Results.BadRequest("Choose csv or xlsx.")
        };
    }

    private static async Task<IResult> ExportCab(string format, DateTime from, ICabService service)
    {
        var items = await service.Get(from);
        return format switch
        {
            "docx" => Results.File(Cab.Word(from, items), "application/vnd.openxmlformats-officedocument.wordprocessingml.document", "cab.docx"),
            "md" => Results.File(Encoding.UTF8.GetBytes(Cab.Markdown(from, items)), "text/markdown", "cab.md"),
            _ => Results.BadRequest("Choose md or docx.")
        };
    }
}
