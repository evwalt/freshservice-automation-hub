using System.IO.Compression;
using System.Xml.Linq;

namespace Hub;

public static class OfficePackage
{
    public static XElement Relationship(string type, string target)
    {
        XNamespace ns = "http://schemas.openxmlformats.org/package/2006/relationships";
        return new XElement(ns + "Relationships",
            new XElement(ns + "Relationship",
                new XAttribute("Id", "rId1"),
                new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/" + type),
                new XAttribute("Target", target)));
    }

    public static byte[] Create(string main, string contentType, XElement document,
        params (string Path, string? Type, XElement Xml)[] extras)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            void Add(string path, XElement xml)
            {
                using var output = zip.CreateEntry(path).Open();
                xml.Save(output);
            }

            XNamespace ns = "http://schemas.openxmlformats.org/package/2006/content-types";
            var types = new XElement(ns + "Types",
                new XElement(ns + "Default", new XAttribute("Extension", "rels"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(ns + "Default", new XAttribute("Extension", "xml"),
                    new XAttribute("ContentType", "application/xml")));
            void Override(string path, string type) => types.Add(new XElement(ns + "Override",
                new XAttribute("PartName", "/" + path), new XAttribute("ContentType", type)));

            Override(main, contentType);
            Add(main, document);
            foreach (var extra in extras)
            {
                Add(extra.Path, extra.Xml);
                if (extra.Type != null)
                {
                    Override(extra.Path, extra.Type);
                }
            }
            Add("[Content_Types].xml", types);
            Add("_rels/.rels", Relationship("officeDocument", main));
        }
        return stream.ToArray();
    }
}
