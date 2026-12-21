using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace Hub;

public sealed class Reporting(
    ITicketService tickets,
    IChangeService changes,
    IAssetService assets,
    IAccessService access) : IReportService
{
    public static readonly string[] Kinds = ["sla", "aging", "response", "changes", "assets"];

    public async Task<Report> Get(string kind, long? group)
    {
        if (!Kinds.Contains(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown report.");
        }
        var now = DateTime.UtcNow;
        var filter = group.HasValue ? $"Group {group}" : "All groups";
        if (kind == "assets")
        {
            var rows = (await assets.Assets()).Select(asset => new[]
            {
                asset.DisplayId.ToString(), asset.Name, asset.UserId?.ToString() ?? "",
                Date(Services.Warranty(asset))
            }).ToList();
            return new Report("Asset inventory", "All assets", ["Asset", "Name", "Assigned user", "Warranty expiry (UTC)"], rows);
        }
        if (kind == "changes")
        {
            var rows = (await changes.Changes()).OrderBy(change => change.PlannedStartDate)
                .Select(change => new[]
                {
                    change.Id.ToString(), change.Subject, Date(change.PlannedStartDate),
                    Date(change.PlannedEndDate), change.Status.ToString()
                }).ToList();
            return new Report("Change calendar", "All changes", ["Change", "Subject", "Start (UTC)", "End (UTC)", "Status"], rows);
        }

        var all = (await tickets.Tickets()).Where(ticket => !group.HasValue || ticket.GroupId == group).ToList();
        var names = (await access.Groups()).ToDictionary(item => item.Id, item => item.Name);
        string GroupName(long? id) => id.HasValue ? names.GetValueOrDefault(id.Value, id.ToString()!) : "Unassigned";

        if (kind == "aging")
        {
            var rows = all.Where(Open).GroupBy(ticket => ticket.GroupId)
                .Select(g => new[]
                {
                    GroupName(g.Key), g.Count().ToString(),
                    Number(g.Average(ticket => (now - ticket.CreatedAt).TotalHours))
                }).ToList();
            return new Report("Ticket aging by group", filter, ["Group", "Open tickets", "Average age (hours)"], rows);
        }
        if (kind == "response")
        {
            var rows = all.Where(ticket => ticket.Stats?.FirstRespondedAt != null)
                .GroupBy(ticket => ticket.GroupId).Select(g => new[]
                {
                    GroupName(g.Key), g.Count().ToString(),
                    Number(g.Average(ticket => (ticket.Stats!.FirstRespondedAt!.Value - ticket.CreatedAt).TotalMinutes))
                }).ToList();
            return new Report("First response time", filter, ["Group", "Responded tickets", "Average minutes"], rows);
        }

        var breaches = all.Where(ticket => Open(ticket) && ticket.DueBy < now)
            .Select(ticket => new[]
            {
                ticket.Id.ToString(), ticket.Subject, GroupName(ticket.GroupId), Date(ticket.DueBy)
            }).ToList();
        return new Report("SLA breaches", filter, ["Ticket", "Subject", "Group", "Due (UTC)"], breaches);
    }

    private static bool Open(Ticket ticket) => ticket.Status is not (4 or 5);

    private static string Number(double number) => number.ToString("F1", CultureInfo.InvariantCulture);

    public static string Date(DateTime? date) => date?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "";

    public static byte[] Csv(Report report)
    {
        // Prevent spreadsheet applications from treating exported text as a formula.
        string Cell(string value)
        {
            var safe = value.Length > 0 && "=+-@\t\r".Contains(value[0]) ? "'" + value : value;
            return "\"" + safe.Replace("\"", "\"\"") + "\"";
        }
        var rows = new[] { new[] { report.Title }, new[] { report.Filter }, report.Columns }.Concat(report.Rows);
        return Encoding.UTF8.GetBytes(string.Join("\r\n", rows.Select(row => string.Join(",", row.Select(Cell)))));
    }

    public static byte[] Excel(Report report)
    {
        XNamespace spreadsheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace relationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        var rows = new[] { new[] { report.Title }, new[] { report.Filter }, report.Columns }.Concat(report.Rows);
        var sheetData = new XElement(spreadsheet + "sheetData");
        foreach (var row in rows)
        {
            var cells = row.Select(value => new XElement(spreadsheet + "c",
                new XAttribute("t", "inlineStr"),
                new XElement(spreadsheet + "is", new XElement(spreadsheet + "t", value))));
            sheetData.Add(new XElement(spreadsheet + "row", cells));
        }
        var sheet = new XElement(spreadsheet + "worksheet", sheetData);
        var workbook = new XElement(spreadsheet + "workbook",
            new XAttribute(XNamespace.Xmlns + "r", relationships),
            new XElement(spreadsheet + "sheets",
                new XElement(spreadsheet + "sheet", new XAttribute("name", "Report"),
                    new XAttribute("sheetId", 1), new XAttribute(relationships + "id", "rId1"))));
        return OfficePackage.Create("xl/workbook.xml",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml", workbook,
            ("xl/worksheets/sheet1.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml", sheet),
            ("xl/_rels/workbook.xml.rels", null, OfficePackage.Relationship("worksheet", "worksheets/sheet1.xml")));
    }
}
