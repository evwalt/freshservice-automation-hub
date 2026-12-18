using Hub;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<HubDb>(options =>
{
    var sql = builder.Configuration.GetConnectionString("SqlServer");
    if (string.IsNullOrEmpty(sql))
    {
        options.UseSqlite(builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=hub.db");
    }
    else
    {
        options.UseSqlServer(sql);
    }
});
builder.Services.AddHttpClient<IFreshservice, FreshserviceClient>(http =>
{
    http.BaseAddress = new Uri(builder.Configuration["Freshservice:BaseUrl"] ?? "http://localhost:5081/api/v2/");
});
builder.Services.AddScoped<Services>();
builder.Services.AddScoped<ITicketService>(services => services.GetRequiredService<Services>());
builder.Services.AddScoped<IChangeService>(services => services.GetRequiredService<Services>());
builder.Services.AddScoped<IAssetService>(services => services.GetRequiredService<Services>());
builder.Services.AddScoped<IAccessService>(services => services.GetRequiredService<Services>());
builder.Services.AddScoped<ISyncService>(services => services.GetRequiredService<Services>());
builder.Services.AddHostedService<SyncWorker>();
builder.Services.AddScoped<Workflow>();
builder.Services.AddScoped<Reconciliation>();
builder.Services.AddScoped<Reporting>();
builder.Services.AddScoped<IReportService>(services => services.GetRequiredService<Reporting>());
builder.Services.AddScoped<Cab>();
builder.Services.AddScoped<ICabService>(services => services.GetRequiredService<Cab>());
builder.Services.AddOpenApi();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<HubDb>().Database.MigrateAsync();
}

app.MapGet("/health", () => Results.Ok());
app.MapOpenApi();
app.MapHubApi();
app.UseAntiforgery();
app.MapRazorComponents<Hub.Components.App>().AddInteractiveServerRenderMode();
app.Run();

public partial class Program
{
}
