using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace Hub;
public record Report(string Title, string Filter, string[] Columns, List<string[]> Rows);
public sealed class Reporting(ITicketService tickets, IChangeService changes, IAssetService assets, IAccessService access)
{
    public async Task<Report> Get(string kind, long? group)
    {
        var now = DateTime.UtcNow;
        var filter = group.HasValue ? $"Group {group}" : "All groups";
        if (kind == "assets") return new("Asset inventory", "All assets", ["Asset","Name","Assigned user","Warranty expiry (UTC)"], (await assets.Assets()).Select(x => new[] { x.DisplayId.ToString(), x.Name, x.UserId?.ToString() ?? "", Date(Services.Warranty(x)) }).ToList());
        if (kind == "changes") return new("Change calendar", "All changes", ["Change","Subject","Start (UTC)","End (UTC)","Status"], (await changes.Changes()).OrderBy(x=>x.PlannedStartDate).Select(x=>new[]{x.Id.ToString(),x.Subject,Date(x.PlannedStartDate),Date(x.PlannedEndDate),x.Status.ToString()}).ToList());
        var all = (await tickets.Tickets()).Where(t => !group.HasValue || t.GroupId == group).ToList();
        var names = (await access.Groups()).ToDictionary(x=>x.Id,x=>x.Name);
        string GroupName(long? id) => id.HasValue ? names.GetValueOrDefault(id.Value,id.ToString()!) : "Unassigned";
        if (kind == "aging") return new("Ticket aging by group",filter,["Group","Open tickets","Average age (hours)"],all.Where(Open).GroupBy(x=>x.GroupId).Select(g=>new[]{GroupName(g.Key),g.Count().ToString(),Number(g.Average(x=>(now-x.CreatedAt).TotalHours))}).ToList());
        if (kind == "response") return new("First response time", filter, ["Group","Responded tickets","Average minutes"],all.Where(x=>x.Stats?.FirstRespondedAt!=null).GroupBy(x=>x.GroupId).Select(g=>new[]{GroupName(g.Key),g.Count().ToString(),Number(g.Average(x=>(x.Stats!.FirstRespondedAt!.Value-x.CreatedAt).TotalMinutes))}).ToList());
        return new("SLA breaches",filter,["Ticket","Subject","Group","Due (UTC)"], all.Where(x=>Open(x)&&x.DueBy<now).Select(x=>new[]{x.Id.ToString(),x.Subject,GroupName(x.GroupId),Date(x.DueBy)}).ToList());
    }
    private static bool Open(Ticket t) => t.Status is not (4 or 5);
    private static string Number(double n) => n.ToString("F1",CultureInfo.InvariantCulture);
    public static string Date(DateTime? date) => date?.ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture) ?? "";
    public static byte[] Csv(Report report)
    {
        string Cell(string value) => "\"" + (value.Length>0 && "=+-@".Contains(value[0]) ? "'"+value : value).Replace("\"","\"\"") + "\"";
        return Encoding.UTF8.GetBytes(string.Join("\r\n", new[] { new[]{report.Title},new[]{report.Filter},report.Columns }.Concat(report.Rows).Select(row=>string.Join(",",row.Select(Cell)))));
    }
    public static byte[] Excel(Report report)
    {
        XNamespace s = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace r = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        var rows = new[] { new[]{report.Title},new[]{report.Filter},report.Columns }.Concat(report.Rows);
        var sheet = new XElement(s+"worksheet", new XElement(s+"sheetData", rows.Select(row=>new XElement(s+"row",row.Select(value=>new XElement(s+"c",new XAttribute("t","inlineStr"),new XElement(s+"is",new XElement(s+"t",value))))))));
        return OfficePackage.Create("xl/workbook.xml","application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml",new XElement(s+"workbook",new XAttribute(XNamespace.Xmlns+"r",r),new XElement(s+"sheets",new XElement(s+"sheet",new XAttribute("name","Report"),new XAttribute("sheetId",1),new XAttribute(r+"id","rId1")))), ("xl/worksheets/sheet1.xml","application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml",sheet), ("xl/_rels/workbook.xml.rels",null,OfficePackage.Relationship("worksheet","worksheets/sheet1.xml")));
    }
}
public static class OfficePackage
{
    public static XElement Relationship(string type,string target)
    {
        XNamespace ns="http://schemas.openxmlformats.org/package/2006/relationships";
        return new XElement(ns+"Relationships",new XElement(ns+"Relationship",new XAttribute("Id","rId1"),new XAttribute("Type","http://schemas.openxmlformats.org/officeDocument/2006/relationships/"+type),new XAttribute("Target",target)));
    }
    public static byte[] Create(string main,string contentType,XElement document,params (string Path,string? Type,XElement Xml)[] extras)
    {
        using var stream=new MemoryStream();
        using(var zip=new ZipArchive(stream,ZipArchiveMode.Create,true))
        {
            void Add(string path,XElement xml) { using var output=zip.CreateEntry(path).Open(); xml.Save(output); }
            XNamespace ct="http://schemas.openxmlformats.org/package/2006/content-types";
            var types=new XElement(ct+"Types",new XElement(ct+"Default",new XAttribute("Extension","rels"),new XAttribute("ContentType","application/vnd.openxmlformats-package.relationships+xml")),new XElement(ct+"Default",new XAttribute("Extension","xml"),new XAttribute("ContentType","application/xml")));
            void Override(string path,string type) => types.Add(new XElement(ct+"Override",new XAttribute("PartName","/"+path),new XAttribute("ContentType",type)));
            Override(main,contentType);
            Add(main,document);
            foreach(var extra in extras) { Add(extra.Path,extra.Xml); if(extra.Type!=null) Override(extra.Path,extra.Type); }
            Add("[Content_Types].xml",types);
            Add("_rels/.rels",Relationship("officeDocument",main));
        }
        return stream.ToArray();
    }
}
