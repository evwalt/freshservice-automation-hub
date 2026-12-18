using Hub;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<HubDb>(o => {
    var sql = builder.Configuration.GetConnectionString("SqlServer");
    if (string.IsNullOrEmpty(sql)) o.UseSqlite(builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=hub.db");
    else o.UseSqlServer(sql);
    o.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
});
builder.Services.AddHttpClient<IFreshservice, FreshserviceClient>(http => http.BaseAddress = new Uri(builder.Configuration["Freshservice:BaseUrl"] ?? "http://localhost:5081/api/v2/"));
builder.Services.AddScoped<Services>();
builder.Services.AddScoped<ITicketService>(s => s.GetRequiredService<Services>());
builder.Services.AddScoped<IChangeService>(s => s.GetRequiredService<Services>());
builder.Services.AddScoped<IAssetService>(s => s.GetRequiredService<Services>());
builder.Services.AddScoped<IAccessService>(s => s.GetRequiredService<Services>());
builder.Services.AddScoped<ISyncService>(s => s.GetRequiredService<Services>());
builder.Services.AddHostedService<SyncWorker>();
builder.Services.AddScoped<Workflow>();
builder.Services.AddScoped<Reconciliation>();
builder.Services.AddScoped<Reporting>();
builder.Services.AddScoped<Cab>();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
var app = builder.Build();
using (var scope = app.Services.CreateScope()) await scope.ServiceProvider.GetRequiredService<HubDb>().Database.MigrateAsync();
app.MapGet("/health", () => Results.Ok());
app.MapGet("/api/tickets", (ITicketService s) => s.Tickets());
app.MapGet("/api/changes", (IChangeService s) => s.Changes());
app.MapGet("/api/assets", (IAssetService s) => s.Assets());
app.MapGet("/api/agents", (IAccessService s) => s.Agents());
app.MapGet("/api/groups", (IAccessService s) => s.Groups());
app.MapPost("/api/sync", async (ISyncService s) => { await s.Sync(); return Results.Ok(); });
app.MapPost("/api/webhook", async (HttpRequest request, WorkflowEvent ev, Workflow workflow) =>
{
    if (!workflow.Authorized(request.Headers["X-Webhook-Secret"].ToString())) return Results.Unauthorized();
    if (string.IsNullOrWhiteSpace(ev.EventId) || ev.EventId.Length > 150 || ev.TicketId <= 0) return Results.BadRequest();
    return Results.Ok(new { created = await workflow.Handle(ev) });
});
app.MapPost("/api/access/preview", async (AccessRequest request, Reconciliation service) => Results.Ok(await service.Preview(request.Roster)));
app.MapPost("/api/access/apply", async (AccessRequest request, Reconciliation service) =>
{
    try { return Results.Ok(new { applied = await service.Apply(request) }); }
    catch (InvalidOperationException) { return Results.Conflict(); }
});
app.MapGet("/api/reports/{kind}/{format}", async (string kind, string format, long? group, Reporting reports) =>
{
    var report = await reports.Get(kind,group);
    return format == "xlsx" ? Results.File(Reporting.Excel(report), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", kind+".xlsx") : Results.File(Reporting.Csv(report),"text/csv",kind+".csv");
});
app.MapGet("/api/cab/{format}", async (string format, DateTime from, Cab service) =>
{
    var items = await service.Get(from);
    return format == "docx" ? Results.File(Cab.Word(from,items),"application/vnd.openxmlformats-officedocument.wordprocessingml.document","cab.docx") : Results.File(System.Text.Encoding.UTF8.GetBytes(Cab.Markdown(from,items)),"text/markdown","cab.md");
});
app.UseAntiforgery();
app.MapRazorComponents<Hub.Components.App>().AddInteractiveServerRenderMode();
app.Run();
