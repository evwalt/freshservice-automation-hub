using System.Text;
using System.Xml.Linq;

namespace Hub;

public sealed class Cab(IChangeService changes, IConfiguration config) : ICabService
{
    // Freshservice change statuses: 1 Open, 2 Planning, 3 Awaiting Approval, 4 Pending Release, 5 Pending Review, 6 Closed.
    // Changes in review have already been implemented, so CAB sees the first four.
    public static bool Pending(int status) => status is >= 1 and <= 4;

    public bool InFreeze(DateTime? start, DateTime? end)
    {
        if (!start.HasValue)
        {
            return false;
        }
        var freezeStart = config.GetValue<DateTime>("Freeze:Start");
        var freezeEnd = config.GetValue<DateTime>("Freeze:End");
        return start < freezeEnd && (end ?? start) >= freezeStart;
    }

    public async Task<List<CabItem>> Get(DateTime from)
    {
        var until = from.AddDays(7);
        return (await changes.Changes())
            .Where(change => Pending(change.Status) && change.PlannedStartDate >= from && change.PlannedStartDate < until)
            .OrderBy(change => change.PlannedStartDate)
            .Select(change => new CabItem(change.Id, change.Subject, change.Risk, change.Impact,
                change.PlannedStartDate, change.PlannedEndDate, change.BackoutPlan ?? "",
                change.ApprovalStatus?.ToString() ?? Field(change, "approval_status"),
                InFreeze(change.PlannedStartDate, change.PlannedEndDate)))
            .ToList();
    }

    private static string Field(Change change, string key) => change.CustomFields?.GetValueOrDefault(key).ToString() ?? "";

    public static string Markdown(DateTime from, IEnumerable<CabItem> items)
    {
        var builder = new StringBuilder($"# Weekly CAB pack\n\nWeek of {from:yyyy-MM-dd} (UTC)\n");
        foreach (var item in items)
        {
            builder.AppendLine($"\n## Change {item.Id} - {item.Subject}");
            builder.AppendLine($"\nRisk: {item.Risk}; impact: {item.Impact}");
            builder.AppendLine($"\nWindow: {Reporting.Date(item.Start)} to {Reporting.Date(item.End)} UTC");
            builder.AppendLine($"\nApproval: {item.Approval}");
            builder.AppendLine($"\nRollback: {item.Rollback}");
            builder.AppendLine($"\nFreeze conflict: {(item.Freeze ? "YES" : "No")}");
        }
        return builder.ToString();
    }

    public static byte[] Word(DateTime from, IEnumerable<CabItem> items)
    {
        XNamespace word = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        var paragraphs = Markdown(from, items).Split('\n').Select(line =>
            new XElement(word + "p", new XElement(word + "r", new XElement(word + "t", line.TrimStart('#', ' ')))));
        var document = new XElement(word + "document", new XElement(word + "body", paragraphs));
        return OfficePackage.Create("word/document.xml", "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml", document);
    }
}
