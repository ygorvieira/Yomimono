using System.Xml.Linq;
using Shouldly;
using Yomimono.Core.Epub;
using Yomimono.Core.Models;

namespace Yomimono.Tests.Core;

public class EpubBuilderHrefTests
{
    private readonly EpubBuilder _sut = new();

    [Fact]
    public async Task ManifestHrefs_AreRelativeToOpfDirectory()
    {
        var doc = new StructuredDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [new Chapter("Ch1", [new Paragraph("Text")])]);

        var epub = await _sut.BuildAsync(doc);

        var opf = epub.Resources.First(r => r.Path == "OEBPS/package.opf");
        var xml = XDocument.Parse(System.Text.Encoding.UTF8.GetString(opf.Data));

        var hrefs = xml.Descendants()
            .Where(d => d.Name.LocalName == "item")
            .Attributes("href")
            .Select(a => a.Value)
            .ToList();

        hrefs.ShouldAllBe(h => !h.StartsWith("OEBPS/"),
            "hrefs no manifest devem ser relativos ao diretorio do OPF");
    }

    [Fact]
    public async Task ManifestChapterHref_IsCorrect()
    {
        var doc = new StructuredDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [new Chapter("Ch1", [new Paragraph("Text")])]);

        var epub = await _sut.BuildAsync(doc);

        var opf = epub.Resources.First(r => r.Path == "OEBPS/package.opf");
        var xml = XDocument.Parse(System.Text.Encoding.UTF8.GetString(opf.Data));

        var chapterItem = xml.Descendants()
            .First(d => d.Name.LocalName == "item" && d.Attribute("id")?.Value == "chapter_001");

        chapterItem.Attribute("href")?.Value.ShouldBe("xhtml/chapter_001.xhtml");
    }

    [Fact]
    public async Task ManifestNavHref_IsCorrect()
    {
        var doc = new StructuredDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [new Chapter("Ch1", [new Paragraph("Text")])]);

        var epub = await _sut.BuildAsync(doc);

        var opf = epub.Resources.First(r => r.Path == "OEBPS/package.opf");
        var xml = XDocument.Parse(System.Text.Encoding.UTF8.GetString(opf.Data));

        var navItem = xml.Descendants()
            .First(d => d.Name.LocalName == "item" && d.Attribute("id")?.Value == "nav");

        navItem.Attribute("href")?.Value.ShouldBe("xhtml/nav.xhtml");
    }

    [Fact]
    public async Task ManifestCssHref_IsCorrect()
    {
        var doc = new StructuredDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [new Chapter("Ch1", [new Paragraph("Text")])]);

        var epub = await _sut.BuildAsync(doc);

        var opf = epub.Resources.First(r => r.Path == "OEBPS/package.opf");
        var xml = XDocument.Parse(System.Text.Encoding.UTF8.GetString(opf.Data));

        var cssItem = xml.Descendants()
            .First(d => d.Name.LocalName == "item" && d.Attribute("id")?.Value == "css");

        cssItem.Attribute("href")?.Value.ShouldBe("styles/epub.css");
    }

    [Fact]
    public async Task SpineNav_HasLinearNo()
    {
        var doc = new StructuredDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [new Chapter("Ch1", [new Paragraph("Text")])]);

        var epub = await _sut.BuildAsync(doc);

        var opf = epub.Resources.First(r => r.Path == "OEBPS/package.opf");
        var xml = XDocument.Parse(System.Text.Encoding.UTF8.GetString(opf.Data));

        var navSpineItem = xml.Descendants()
            .First(d => d.Name.LocalName == "itemref" && d.Attribute("idref")?.Value == "nav");

        navSpineItem.Attribute("linear")?.Value.ShouldBe("no");
    }
}
