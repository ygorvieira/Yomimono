using System.IO.Compression;
using System.Xml.Linq;
using Shouldly;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using Yomimono.Core.Analysis;
using Yomimono.Core.Epub;
using Yomimono.Core.Services;
using Yomimono.PdfReader;

namespace Yomimono.Tests.Integration;

public class EndToEndTests
{
    [Fact]
    public async Task ConvertPdfToEpub_ProducesValidEpub()
    {
        var (orchestrator, pdfStream, epubStream) = SetupTest();

        await orchestrator.ConvertAsync(pdfStream, epubStream);

        epubStream.Position = 0;
        using var archive = new ZipArchive(epubStream, ZipArchiveMode.Read, leaveOpen: true);

        archive.GetEntry("mimetype").ShouldNotBeNull();
        archive.GetEntry("META-INF/container.xml").ShouldNotBeNull();

        var opfEntry = archive.GetEntry("OEBPS/package.opf");
        opfEntry.ShouldNotBeNull();

        using var opfReader = new StreamReader(opfEntry.Open());
        var opf = XDocument.Parse(await opfReader.ReadToEndAsync());

        var spine = opf.Descendants().First(d => d.Name.LocalName == "spine");
        var spineItems = spine.Descendants().ToList();
        spineItems.Count.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task ConvertPdfToEpub_SpineContainsChapterRefs()
    {
        var (orchestrator, pdfStream, epubStream) = SetupTest();

        await orchestrator.ConvertAsync(pdfStream, epubStream);

        epubStream.Position = 0;
        using var archive = new ZipArchive(epubStream, ZipArchiveMode.Read, leaveOpen: true);

        var opfEntry = archive.GetEntry("OEBPS/package.opf");
        using var opfReader = new StreamReader(opfEntry!.Open());
        var opf = XDocument.Parse(await opfReader.ReadToEndAsync());

        var spine = opf.Descendants().First(d => d.Name.LocalName == "spine");
        var spineIdRefs = spine.Descendants()
            .Select(d => d.Attribute("idref")?.Value)
            .Where(v => v is not null)
            .ToList();

        spineIdRefs.ShouldContain(v => v!.StartsWith("chapter_"));
    }

    [Fact]
    public async Task ConvertPdfToEpub_ChapterXhtmlIsInArchive()
    {
        var (orchestrator, pdfStream, epubStream) = SetupTest();

        await orchestrator.ConvertAsync(pdfStream, epubStream);

        epubStream.Position = 0;
        using var archive = new ZipArchive(epubStream, ZipArchiveMode.Read, leaveOpen: true);

        var hasChapter = archive.Entries.Any(e => e.FullName.StartsWith("OEBPS/xhtml/chapter_"));
        hasChapter.ShouldBeTrue();
    }

    [Fact]
    public async Task ConvertPdfToEpub_NavXhtmlIsInArchive()
    {
        var (orchestrator, pdfStream, epubStream) = SetupTest();

        await orchestrator.ConvertAsync(pdfStream, epubStream);

        epubStream.Position = 0;
        using var archive = new ZipArchive(epubStream, ZipArchiveMode.Read, leaveOpen: true);

        archive.GetEntry("OEBPS/xhtml/nav.xhtml").ShouldNotBeNull();
    }

    [Fact]
    public async Task ConvertPdfToEpub_SpineItemCountMatchesChapterCount()
    {
        var pdfBytes = CreateSamplePdf();

        var reader = new PdfPigReader();
        var analyzer = new ContentAnalyzer();
        var builder = new EpubBuilder();
        var writer = new EpubWriter();
        var orchestrator = new ConversionOrchestrator(reader, analyzer, builder, writer);

        await using var pdfStream = new MemoryStream(pdfBytes);
        await using var epubStream = new MemoryStream();
        await orchestrator.ConvertAsync(pdfStream, epubStream);

        epubStream.Position = 0;
        using var archive = new ZipArchive(epubStream, ZipArchiveMode.Read, leaveOpen: true);

        var opfEntry = archive.GetEntry("OEBPS/package.opf");
        using var opfReader = new StreamReader(opfEntry!.Open());
        var opf = XDocument.Parse(await opfReader.ReadToEndAsync());

        var spineItems = opf.Descendants()
            .Where(d => d.Name.LocalName == "itemref")
            .ToList();

        spineItems.Count.ShouldBe(2);
    }

    private static (ConversionOrchestrator, MemoryStream pdf, MemoryStream epub) SetupTest()
    {
        var reader = new PdfPigReader();
        var analyzer = new ContentAnalyzer();
        var builder = new EpubBuilder();
        var writer = new EpubWriter();
        var orchestrator = new ConversionOrchestrator(reader, analyzer, builder, writer);

        var pdfBytes = CreateSamplePdf();
        var pdfStream = new MemoryStream(pdfBytes);
        var epubStream = new MemoryStream();

        return (orchestrator, pdfStream, epubStream);
    }

    private static byte[] CreateSamplePdf()
    {
        using var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);

        var page = builder.AddPage(PageSize.A4);
        page.AddText("Chapter One", 24, new PdfPoint(100, 750), font);
        page.AddText("Hello World", 12, new PdfPoint(100, 700), font);
        page.AddText("This is a paragraph.", 12, new PdfPoint(100, 680), font);

        return builder.Build();
    }
}
