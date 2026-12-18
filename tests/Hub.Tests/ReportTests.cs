using System.IO.Compression;
using System.Text;
using Bunit;
using Hub;
using Hub.Components;
using Xunit;

public class ReportTests
{
    [Fact]
    public async Task GroupFilterIsAppliedAndIncludedInBothExportFormats()
    {
        var reportSource = new ReportSource();
        var reporting = new Reporting(reportSource, reportSource, reportSource, reportSource);
        var report = await reporting.Get("sla", 10);

        Assert.Equal("Group 10", report.Filter);
        var row = Assert.Single(report.Rows);
        Assert.Contains("Provision access", row);

        var csv = Encoding.UTF8.GetString(Reporting.Csv(report));
        Assert.Contains("\"Group 10\"", csv);
        Assert.Contains("Provision access", csv);
        Assert.DoesNotContain("Wrong group", csv);

        using var zip = new ZipArchive(new MemoryStream(Reporting.Excel(report)));
        using var xml = new StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        var sheet = xml.ReadToEnd();
        Assert.Contains("Group 10", sheet);
        Assert.Contains("Provision access", sheet);
        Assert.DoesNotContain("Wrong group", sheet);
    }

    [Fact]
    public void TableShowsTitleFilterAndAccessibleHeadings()
    {
        using var context = new BunitContext();
        var report = new Report("SLA breaches", "Group 10", ["Ticket", "Subject"],
            [["101", "Provision access"]]);

        var component = context.Render<ReportTable>(parameters => parameters.Add(x => x.Data, report));

        Assert.Equal("Group 10", component.Find("p").TextContent);
        Assert.Equal(2, component.FindAll("th[scope=col]").Count);
        Assert.Equal("SLA breaches (1 rows)", component.Find("caption").TextContent);
        Assert.Contains("Provision access", component.Find("tbody").TextContent);
    }

    private sealed class ReportSource : ITicketService, IChangeService, IAssetService, IAccessService
    {
        public Task<List<Ticket>> Tickets(CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            return Task.FromResult(new List<Ticket>
            {
                new(101, "Provision access", 2, 2, 10, null, null, now.AddDays(-2), now, now.AddDays(-1), null, null),
                new(102, "Wrong group", 2, 2, 20, null, null, now.AddDays(-2), now, now.AddDays(-1), null, null),
                new(103, "Resolved", 4, 2, 10, null, null, now.AddDays(-2), now, now.AddDays(-1), null, null)
            });
        }

        public Task<List<Change>> Changes(CancellationToken ct = default) => Task.FromResult(new List<Change>());
        public Task<List<Asset>> Assets(CancellationToken ct = default) => Task.FromResult(new List<Asset>());
        public Task<List<Agent>> Agents(CancellationToken ct = default) => Task.FromResult(new List<Agent>());
        public Task<List<Group>> Groups(CancellationToken ct = default) =>
            Task.FromResult(new List<Group> { new(10, "Access"), new(20, "Equipment") });
    }
}
