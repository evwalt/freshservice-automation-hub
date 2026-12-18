using Hub;
using Hub.Components;
using Bunit;
using Xunit;
using System.IO.Compression;

public class ReportTests
{
    [Fact]
    public void TableShowsFiltersAndAccessibleHeadings()
    {
        using var context = new BunitContext();
        var report = new Report("SLA breaches","Group 10",["Ticket","Subject"],[["101","Provision access"]]);
        var component = context.Render<ReportTable>(p => p.Add(x=>x.Data,report));
        Assert.Equal("Group 10",component.Find("p").TextContent);
        Assert.Equal(2,component.FindAll("th[scope=col]").Count);
        Assert.Contains("Provision access",component.Markup);
        using var zip = new ZipArchive(new MemoryStream(Reporting.Excel(report)));
        Assert.NotNull(zip.GetEntry("xl/worksheets/sheet1.xml"));
    }
}
