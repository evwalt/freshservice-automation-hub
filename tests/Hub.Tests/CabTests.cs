using System.IO.Compression;
using Bunit;
using Hub;
using Hub.Components.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class CabTests
{
    [Theory]
    [InlineData("2027-01-14T12:00:00", "2027-01-14T23:59:59", false)]
    [InlineData("2027-01-14T12:00:00", "2027-01-15T00:00:00", true)]
    [InlineData("2027-01-15T00:00:00", null, true)]
    [InlineData("2027-04-15T23:59:59", null, true)]
    [InlineData("2027-04-16T00:00:00", null, false)]
    [InlineData(null, null, false)]
    public void FreezeBoundaryDetection(string? start, string? end, bool expected)
    {
        var service = new Cab(new ChangeSource([]), Configuration(
            new DateTime(2027, 1, 15), new DateTime(2027, 4, 16)));

        Assert.Equal(expected, service.InFreeze(Parse(start), Parse(end)));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    [InlineData(5, false)]
    [InlineData(6, false)]
    public async Task PackIncludesEveryChangeNotYetImplemented(int status, bool expected)
    {
        var week = new DateTime(2027, 2, 1);
        var service = new Cab(new ChangeSource([new Change(1, "Patch", status, 1, 1, week, null, week, null)]),
            Configuration(week, week));

        Assert.Equal(expected, (await service.Get(week)).Count == 1);
    }

    [Theory]
    [InlineData("""{"backout_plan":{"description":"<p>Restore</p>","description_text":"Restore"}}""", "Restore")]
    [InlineData("""{"backout_plan":{"description":"Restore"}}""", "Restore")]
    [InlineData("{}", "")]
    public async Task RollbackComesFromTheFreshserviceBackoutPlan(string planning, string expected)
    {
        var week = new DateTime(2027, 2, 1);
        var fields = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, System.Text.Json.JsonElement>>(planning);
        var service = new Cab(new ChangeSource([new Change(1, "Patch", 3, 1, 1, week, null, week, null, 1, fields)]),
            Configuration(week, week));

        Assert.Equal(expected, Assert.Single(await service.Get(week)).Rollback);
    }

    [Fact]
    public async Task UpcomingPendingChangesRenderAndExportWithFreezeWarning()
    {
        var week = DateTime.UtcNow.Date;
        var source = new ChangeSource([
            new Change(1, "Portal patch", 1, 3, 2, week, week.AddHours(1), week, null, 1),
            new Change(2, "Later upgrade", 1, 1, 1, week.AddDays(7), week.AddDays(8), week, null),
            new Change(3, "Closed change", 6, 1, 1, week, week.AddDays(1), week, null)
        ]);
        var service = new Cab(source, Configuration(week.AddDays(-1), week.AddDays(2)));
        var item = Assert.Single(await service.Get(week));

        Assert.Equal(1, item.Id);
        Assert.True(item.Freeze);
        Assert.Contains("Freeze conflict: YES", Cab.Markdown(week, [item]));
        using var zip = new ZipArchive(new MemoryStream(Cab.Word(week, [item])));
        using var xml = new StreamReader(zip.GetEntry("word/document.xml")!.Open());
        Assert.Contains("Portal patch", xml.ReadToEnd());

        using var context = new BunitContext();
        context.Services.AddSingleton(service);
        context.Services.AddSingleton<ICabService>(service);
        var component = context.Render<CabPage>();
        Assert.Contains("Portal patch", component.Find("tbody").TextContent);
        Assert.Contains("YES", component.Find("tbody").TextContent);
        Assert.Single(component.FindAll("tbody tr"));
        Assert.Contains($"/api/cab/docx?from={week:yyyy-MM-dd}", component.Markup);
    }

    private static DateTime? Parse(string? value) => value is null ? null : DateTime.Parse(value);

    private static IConfiguration Configuration(DateTime start, DateTime end)
    {
        return new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Freeze:Start"] = start.ToString("O"),
            ["Freeze:End"] = end.ToString("O")
        }).Build();
    }

    private sealed class ChangeSource(List<Change> values) : IChangeService
    {
        public Task<List<Change>> Changes(CancellationToken ct = default) => Task.FromResult(values);
    }
}
