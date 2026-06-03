using Shouldly;
using Yomimono.Core.Epub;
using Yomimono.Core.Models;

namespace Yomimono.Tests.Core;

public class EpubBuilderTests
{
    private readonly EpubBuilder _sut = new();

    [Fact]
    public async Task BuildAsync_WithNullDocument_ThrowsArgumentNullException()
    {
        await Should.ThrowAsync<ArgumentNullException>(() => _sut.BuildAsync(null!));
    }

    [Fact]
    public async Task BuildAsync_IncludesMimetypeEntry()
    {
        var doc = CreateSingleChapterDocument();

        var result = await _sut.BuildAsync(doc);

        result.Resources.Any(r => r.Path == "mimetype").ShouldBeTrue();
        var mimetype = result.Resources.First(r => r.Path == "mimetype");
        mimetype.MediaType.ShouldBe("text/plain");
    }

    [Fact]
    public async Task BuildAsync_IncludesContainerXml()
    {
        var doc = CreateSingleChapterDocument();

        var result = await _sut.BuildAsync(doc);

        result.Resources.Any(r => r.Path == "META-INF/container.xml").ShouldBeTrue();
    }

    [Fact]
    public async Task BuildAsync_IncludesPackageOpf()
    {
        var doc = CreateSingleChapterDocument();

        var result = await _sut.BuildAsync(doc);

        result.Resources.Any(r => r.Path == "OEBPS/package.opf").ShouldBeTrue();
    }

    [Fact]
    public async Task BuildAsync_IncludesNavXhtml()
    {
        var doc = CreateSingleChapterDocument();

        var result = await _sut.BuildAsync(doc);

        result.Resources.Any(r => r.Path == "OEBPS/xhtml/nav.xhtml").ShouldBeTrue();
    }

    [Fact]
    public async Task BuildAsync_IncludesChapterXhtmlFiles()
    {
        var doc = CreateSingleChapterDocument();

        var result = await _sut.BuildAsync(doc);

        result.Resources.Any(r => r.Path.StartsWith("OEBPS/xhtml/chapter_")).ShouldBeTrue();
    }

    [Fact]
    public async Task BuildAsync_IncludesCssStylesheet()
    {
        var doc = CreateSingleChapterDocument();

        var result = await _sut.BuildAsync(doc);

        result.Resources.Any(r => r.Path == "OEBPS/styles/epub.css").ShouldBeTrue();
    }

    [Fact]
    public async Task BuildAsync_WithImage_IncludedInResources()
    {
        var structured = new StructuredDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [
                new Chapter("Chapter 1",
                [
                    new Paragraph("Text"),
                    new Image([0x89, 0x50, 0x4E, 0x47], "image/png", "test image"),
                ]),
            ]);

        var result = await _sut.BuildAsync(structured);

        result.Resources.Any(r => r.Path.Contains("images/")).ShouldBeTrue();
    }

    [Fact]
    public async Task BuildAsync_MetadataIncludedInOpf()
    {
        var structured = new StructuredDocument(
            new DocumentMetadata("My Book", "John Doe", "pt-BR"),
            [
                new Chapter("Chapter 1", []),
            ]);

        var result = await _sut.BuildAsync(structured);

        var opf = result.Resources.First(r => r.Path == "OEBPS/package.opf");
        var content = System.Text.Encoding.UTF8.GetString(opf.Data);
        content.ShouldContain("My Book");
        content.ShouldContain("John Doe");
        content.ShouldContain("pt-BR");
    }

    [Fact]
    public async Task BuildAsync_MultipleChapters_CreatesMultipleChapterFiles()
    {
        var structured = new StructuredDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [
                new Chapter("Chapter 1", new StructuredBlock[] { new Paragraph("Content 1") }),
                new Chapter("Chapter 2", new StructuredBlock[] { new Paragraph("Content 2") }),
                new Chapter("Chapter 3", new StructuredBlock[] { new Paragraph("Content 3") }),
            ]);

        var result = await _sut.BuildAsync(structured);

        var chapterFiles = result.Resources
            .Where(r => r.Path.StartsWith("OEBPS/xhtml/chapter_"))
            .ToList();
        chapterFiles.Count.ShouldBe(3);
    }

    private static StructuredDocument CreateSingleChapterDocument()
    {
        return new StructuredDocument(
            new DocumentMetadata("Test Book", "Test Author", "en"),
            [
                new Chapter("Chapter 1",
                [
                    new Paragraph("Hello, world!"),
                ]),
            ]);
    }
}
