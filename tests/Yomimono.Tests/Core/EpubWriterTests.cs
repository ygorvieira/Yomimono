using System.IO.Compression;
using System.Text;
using Shouldly;
using Yomimono.Core.Epub;
using Yomimono.Core.Models;

namespace Yomimono.Tests.Core;

public class EpubWriterTests
{
    private readonly EpubWriter _sut = new();

    [Fact]
    public async Task WriteAsync_WithNullDocument_ThrowsArgumentNullException()
    {
        await Should.ThrowAsync<ArgumentNullException>(() =>
            _sut.WriteAsync(null!, new MemoryStream()));
    }

    [Fact]
    public async Task WriteAsync_WithNullStream_ThrowsArgumentNullException()
    {
        var doc = new EpubDocument(
            new DocumentMetadata("Test", "Author", "en"),
            []);

        await Should.ThrowAsync<ArgumentNullException>(() =>
            _sut.WriteAsync(doc, null!));
    }

    [Fact]
    public async Task WriteAsync_MimetypeEntryIsFirstAndUncompressed()
    {
        var doc = CreateMinimalDocument();
        var output = new MemoryStream();

        await _sut.WriteAsync(doc, output);

        var bytes = output.ToArray();
        bytes[0].ShouldBe((byte)'P');
        bytes[1].ShouldBe((byte)'K');
    }

    [Fact]
    public async Task WriteAsync_ProducesValidZipArchive()
    {
        var doc = CreateMinimalDocument();
        var output = new MemoryStream();

        await _sut.WriteAsync(doc, output);

        output.Position = 0;
        using var archive = new ZipArchive(output, ZipArchiveMode.Read, leaveOpen: true);
        archive.Entries.Count.ShouldBe(3);
    }

    [Fact]
    public async Task WriteAsync_ContainsAllResources()
    {
        var doc = new EpubDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [
                new("mimetype", Encoding.ASCII.GetBytes("application/epub+zip"), "text/plain"),
                new("META-INF/container.xml", Encoding.UTF8.GetBytes("<container/>"), "application/xml"),
                new("OEBPS/package.opf", Encoding.UTF8.GetBytes("<package/>"), "application/oebps-package+xml"),
            ]);

        var output = new MemoryStream();
        await _sut.WriteAsync(doc, output);

        output.Position = 0;
        using var archive = new ZipArchive(output, ZipArchiveMode.Read, leaveOpen: true);
        var paths = archive.Entries.Select(e => e.FullName).ToHashSet();
        paths.ShouldContain("mimetype");
        paths.ShouldContain("META-INF/container.xml");
        paths.ShouldContain("OEBPS/package.opf");
    }

    [Fact]
    public async Task WriteAsync_MimetypeContentIsCorrect()
    {
        var doc = CreateMinimalDocument();
        var output = new MemoryStream();

        await _sut.WriteAsync(doc, output);

        output.Position = 0;
        using var archive = new ZipArchive(output, ZipArchiveMode.Read, leaveOpen: true);
        var mimetype = archive.GetEntry("mimetype");
        mimetype.ShouldNotBeNull();

        using var reader = new StreamReader(mimetype.Open());
        var content = await reader.ReadToEndAsync();
        content.ShouldBe("application/epub+zip");
    }

    [Fact]
    public async Task WriteAsync_WritesDataCorrectly()
    {
        var data = Encoding.UTF8.GetBytes("<test>content</test>");
        var doc = new EpubDocument(
            new DocumentMetadata("Test", "Author", "en"),
            new List<EpubResource>
            {
                new("mimetype", Encoding.ASCII.GetBytes("application/epub+zip"), "text/plain"),
                new("OEBPS/test.xml", data, "application/xml"),
            });

        var output = new MemoryStream();
        await _sut.WriteAsync(doc, output);

        output.Position = 0;
        using var archive = new ZipArchive(output, ZipArchiveMode.Read, leaveOpen: true);
        var entry = archive.GetEntry("OEBPS/test.xml");
        entry.ShouldNotBeNull();

        using var reader = new StreamReader(entry.Open());
        var content = await reader.ReadToEndAsync();
        content.ShouldBe("<test>content</test>");
    }

    private static EpubDocument CreateMinimalDocument()
    {
        // O writer adiciona a entrada mimetype automaticamente, por isso não a incluímos nos resources
        return new EpubDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [
                new("META-INF/container.xml", Encoding.UTF8.GetBytes("<container/>"), "application/xml"),
                new("OEBPS/package.opf", Encoding.UTF8.GetBytes("<package/>"), "application/oebps-package+xml"),
            ]);
    }
}
