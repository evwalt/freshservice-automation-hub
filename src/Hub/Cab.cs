using System.Xml.Linq;
using System.Text;

namespace Hub;
public sealed record CabItem(long Id,string Subject,int Risk,int Impact,DateTime? Start,DateTime? End,string Rollback,string Approval,bool Freeze);
public sealed class Cab(IChangeService changes,IConfiguration config)
{
    public bool InFreeze(DateTime? start,DateTime? end)
    {
        if (!start.HasValue) return false;
        var freezeStart=config.GetValue<DateTime>("Freeze:Start");
        var freezeEnd=config.GetValue<DateTime>("Freeze:End");
        return start < freezeEnd && (end ?? start) >= freezeStart;
    }
    public async Task<List<CabItem>> Get(DateTime from)
    {
        var until=from.AddDays(7);
        return (await changes.Changes()).Where(x=>x.Status is 1 or 2 && x.PlannedStartDate>=from && x.PlannedStartDate<until)
            .OrderBy(x=>x.PlannedStartDate).Select(x=>new CabItem(x.Id,x.Subject,x.Risk,x.Impact,x.PlannedStartDate,x.PlannedEndDate,Field(x,"rollback_plan"),x.ApprovalStatus?.ToString() ?? Field(x,"approval_status"),InFreeze(x.PlannedStartDate,x.PlannedEndDate))).ToList();
    }
    private static string Field(Change change,string key) => change.CustomFields?.GetValueOrDefault(key).ToString() ?? "";
    public static string Markdown(DateTime from,IEnumerable<CabItem> items)
    {
        var b=new StringBuilder($"# Weekly CAB pack\n\nWeek of {from:yyyy-MM-dd} (UTC)\n");
        foreach(var x in items)
            b.AppendLine($"\n## Change {x.Id} - {x.Subject}\n\nRisk: {x.Risk}; impact: {x.Impact}\n\nWindow: {Reporting.Date(x.Start)} to {Reporting.Date(x.End)} UTC\n\nApproval: {x.Approval}\n\nRollback: {x.Rollback}\n\nFreeze conflict: {(x.Freeze?"YES":"No")}");
        return b.ToString();
    }
    public static byte[] Word(DateTime from,IEnumerable<CabItem> items)
    {
        XNamespace w="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        var doc=new XElement(w+"document",new XElement(w+"body",Markdown(from,items).Split('\n').Select(line=>new XElement(w+"p",new XElement(w+"r",new XElement(w+"t",line.TrimStart('#',' ')))))));
        return OfficePackage.Create("word/document.xml","application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml",doc);
    }
}
