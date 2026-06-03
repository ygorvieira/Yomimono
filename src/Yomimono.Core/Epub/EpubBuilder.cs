using System.Text;
using System.Xml.Linq;
using Yomimono.Core.Interfaces;
using Yomimono.Core.Models;

namespace Yomimono.Core.Epub;

public class EpubBuilder : IEpubBuilder
{
    private const string XhtmlNamespace = "http://www.w3.org/1999/xhtml";
    private static readonly XNamespace XHtml = XhtmlNamespace;
    private const string OpfNamespace = "http://www.idpf.org/2007/opf";
    private static readonly XNamespace Opf = OpfNamespace;
    private const string DcNamespace = "http://purl.org/dc/elements/1.1/";
    private static readonly XNamespace Dc = DcNamespace;

    private const string OpfDir = "OEBPS/";
    private const string XhtmlDir = "OEBPS/xhtml/";
    private const string StylesDir = "OEBPS/styles/";
    private const string ImagesDir = "OEBPS/images/";

    public Task<EpubDocument> BuildAsync(StructuredDocument document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);

        var resources = new List<EpubResource>();
        var manifestItems = new List<(string Id, string Href, string MediaType)>();

        AddMimetype(resources);
        AddContainerXml(resources);
        AddStylesheet(resources, manifestItems);

        var chapterFiles = new List<string>();
        var navItems = new List<(string Id, string Label, string Href)>();

        for (int i = 0; i < document.Chapters.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var chapter = document.Chapters[i];
            var filePath = $"{XhtmlDir}chapter_{i + 1:D3}.xhtml";
            var href = $"xhtml/chapter_{i + 1:D3}.xhtml";
            var content = BuildChapterXhtml(chapter, i + 1);

            resources.Add(new EpubResource(filePath, Encoding.UTF8.GetBytes(content), "application/xhtml+xml"));
            manifestItems.Add(($"chapter_{i + 1:D3}", href, "application/xhtml+xml"));
            chapterFiles.Add(filePath);
            navItems.Add(($"nav_{i + 1:D3}", string.IsNullOrWhiteSpace(chapter.Title) ? $"Chapter {i + 1}" : chapter.Title, href));
        }

        AddNavXhtml(resources, navItems, manifestItems);

        var imageIndex = 0;
        foreach (var chapter in document.Chapters)
        {
            foreach (var block in chapter.Blocks)
            {
                if (block is Image img)
                {
                    var ext = GetImageExtension(img.MimeType);
                    var filePath = $"{ImagesDir}img_{imageIndex:D4}{ext}";
                    var href = $"images/img_{imageIndex:D4}{ext}";
                    resources.Add(new EpubResource(filePath, img.Data, img.MimeType));
                    manifestItems.Add(($"img_{imageIndex:D4}", href, img.MimeType));
                    imageIndex++;
                }
            }
        }

        var opf = BuildPackageOpf(document.Metadata, manifestItems, chapterFiles);
        resources.Add(new EpubResource($"{OpfDir}package.opf", Encoding.UTF8.GetBytes(opf), "application/oebps-package+xml"));

        return Task.FromResult(new EpubDocument(document.Metadata, resources));
    }

    private static void AddMimetype(List<EpubResource> resources)
    {
        resources.Add(new EpubResource("mimetype", Encoding.ASCII.GetBytes("application/epub+zip"), "text/plain"));
    }

    private static void AddContainerXml(List<EpubResource> resources)
    {
        var container = new XDocument(
            new XElement("container",
                new XAttribute("version", "1.0"),
                new XAttribute(XNamespace.Xmlns + "container", "urn:oasis:names:tc:opendocument:xmlns:container"),
                new XElement("rootfiles",
                    new XElement("rootfile",
                        new XAttribute("full-path", "OEBPS/package.opf"),
                        new XAttribute("media-type", "application/oebps-package+xml")))));

        resources.Add(new EpubResource("META-INF/container.xml", Encoding.UTF8.GetBytes(container.ToString()), "application/xml"));
    }

    private static void AddStylesheet(List<EpubResource> resources, List<(string Id, string Href, string MediaType)> manifestItems)
    {
        var css = @"body { font-family: serif; line-height: 1.5; margin: 1em; }
p { text-indent: 1.5em; margin: 0.5em 0; }
h1 { font-size: 2em; margin: 1em 0 0.5em; }
h2 { font-size: 1.5em; margin: 0.8em 0 0.4em; }
h3 { font-size: 1.2em; margin: 0.6em 0 0.3em; }
img { max-width: 100%; height: auto; }";
        resources.Add(new EpubResource($"{StylesDir}epub.css", Encoding.UTF8.GetBytes(css), "text/css"));
        manifestItems.Add(("css", "styles/epub.css", "text/css"));
    }

    private static string BuildChapterXhtml(Chapter chapter, int number)
    {
        var elements = new List<XElement>();

        foreach (var block in chapter.Blocks)
        {
            switch (block)
            {
                case Heading h:
                    elements.Add(new XElement(XHtml + $"h{h.Level}", new XElement(XHtml + "span", h.Text)));
                    break;
                case Paragraph p:
                    elements.Add(new XElement(XHtml + "p", new XElement(XHtml + "span", p.Text)));
                    break;
            }
        }

        var doc = new XDocument(
            new XDocumentType("html", null, null, null),
            new XElement(XHtml + "html",
                new XAttribute("xmlns", XhtmlNamespace),
                new XElement(XHtml + "head",
                    new XElement(XHtml + "title", chapter.Title ?? $"Chapter {number}"),
                    new XElement(XHtml + "link",
                        new XAttribute("rel", "stylesheet"),
                        new XAttribute("type", "text/css"),
                        new XAttribute("href", "../styles/epub.css"))),
                new XElement(XHtml + "body", elements)));

        return doc.ToString(SaveOptions.OmitDuplicateNamespaces);
    }

    private static void AddNavXhtml(List<EpubResource> resources, List<(string Id, string Label, string Href)> navItems, List<(string Id, string Href, string MediaType)> manifestItems)
    {
        var epubNs = XNamespace.Get("http://www.idpf.org/2007/ops");
        var listItems = navItems.Select(item =>
            new XElement(XHtml + "li",
                new XElement(XHtml + "a",
                    new XAttribute("href", item.Href),
                    item.Label)));

        var doc = new XDocument(
            new XDocumentType("html", null, null, null),
            new XElement(XHtml + "html",
                new XAttribute("xmlns", XhtmlNamespace),
                new XElement(XHtml + "head",
                    new XElement(XHtml + "title", "Table of Contents")),
                new XElement(XHtml + "body",
                    new XElement(XHtml + "nav",
                        new XAttribute(epubNs + "type", "toc"),
                        new XAttribute(XNamespace.Xmlns + "epub", epubNs.NamespaceName),
                        new XElement(XHtml + "h1", "Table of Contents"),
                        new XElement(XHtml + "ol", listItems)))));

        resources.Add(new EpubResource($"{XhtmlDir}nav.xhtml", Encoding.UTF8.GetBytes(doc.ToString(SaveOptions.OmitDuplicateNamespaces)), "application/xhtml+xml"));
        manifestItems.Add(("nav", "xhtml/nav.xhtml", "application/xhtml+xml"));
    }

    private static string BuildPackageOpf(DocumentMetadata metadata, List<(string Id, string Href, string MediaType)> manifestItems, List<string> chapterFiles)
    {
        var manifestElements = manifestItems.Select(item =>
            new XElement(Opf + "item",
                new XAttribute("id", item.Id),
                new XAttribute("href", item.Href),
                new XAttribute("media-type", item.MediaType)));

        var spineElements = chapterFiles.Select((_, i) =>
            new XElement(Opf + "itemref",
                new XAttribute("idref", $"chapter_{i + 1:D3}")));

        spineElements = spineElements.Prepend(
            new XElement(Opf + "itemref",
                new XAttribute("idref", "nav"),
                new XAttribute("linear", "no")));

        var package = new XDocument(
            new XElement(Opf + "package",
                new XAttribute("version", "3.0"),
                new XAttribute("unique-identifier", "book-id"),
                new XAttribute(XNamespace.Xmlns + "opf", OpfNamespace),
                new XAttribute(XNamespace.Xmlns + "dc", DcNamespace),
                new XElement(Opf + "metadata",
                    new XElement(Dc + "title", metadata.Title),
                    new XElement(Dc + "creator", metadata.Author),
                    new XElement(Dc + "language", metadata.Language),
                    new XElement(Dc + "identifier",
                        new XAttribute("id", "book-id"),
                        $"urn:uuid:{Guid.NewGuid()}")),
                new XElement(Opf + "manifest", manifestElements),
                new XElement(Opf + "spine", spineElements)));

        return package.ToString(SaveOptions.OmitDuplicateNamespaces);
    }

    private static string GetImageExtension(string mimeType) => mimeType switch
    {
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        "image/gif" => ".gif",
        "image/webp" => ".webp",
        "image/svg+xml" => ".svg",
        _ => ".png"
    };
}
