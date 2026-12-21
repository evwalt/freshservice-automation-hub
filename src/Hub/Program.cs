using Hub;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
// Serves the Blazor script when the hub runs from build output. Published releases carry it in wwwroot.
builder.WebHost.UseStaticWebAssets();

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
builder.Services.AddAuthentication(OperatorAuthentication.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, OperatorAuthentication>(OperatorAuthentication.SchemeName, null);
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddOpenApi();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<HubDb>().Database.MigrateAsync();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok()).AllowAnonymous();
app.MapOpenApi();
app.MapHubApi();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<Hub.Components.App>().AddInteractiveServerRenderMode();
app.Run();

public partial class Program
{
}
