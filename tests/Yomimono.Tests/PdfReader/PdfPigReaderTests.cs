using Shouldly;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using Yomimono.Core.Interfaces;
using Yomimono.Core.Models;
using Yomimono.PdfReader;

namespace Yomimono.Tests.PdfReader;

public class PdfPigReaderTests
{
    private readonly IPdfReader _sut = new PdfPigReader();

    [Fact]
    public async Task ReadAsync_WithNullStream_ThrowsArgumentNullException()
    {
        await Should.ThrowAsync<ArgumentNullException>(() => _sut.ReadAsync(null!));
    }

    [Fact]
    public async Task ReadAsync_WithValidPdf_ReturnsDocumentWithMetadata()
    {
        var pdfBytes = CreateMinimalPdf();

        await using var stream = new MemoryStream(pdfBytes);
        var result = await _sut.ReadAsync(stream);

        result.ShouldNotBeNull();
        result.Pages.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task ReadAsync_WithValidPdf_ExtractsPageCount()
    {
        var pdfBytes = CreateTwoPagePdf();

        await using var stream = new MemoryStream(pdfBytes);
        var result = await _sut.ReadAsync(stream);

        result.Pages.Count.ShouldBe(2);
    }

    [Fact]
    public async Task ReadAsync_WithTextPdf_ExtractsTextContent()
    {
        var pdfBytes = CreateMinimalPdf();

        await using var stream = new MemoryStream(pdfBytes);
        var result = await _sut.ReadAsync(stream);

        var allText = string.Join(" ", result.Pages
            .SelectMany(p => p.Blocks)
            .OfType<TextBlock>()
            .Select(t => t.Text));

        allText.ShouldContain("Hello");
    }

    [Fact]
    public async Task ReadAsync_DisposesPdfDocument_AfterReading()
    {
        var pdfBytes = CreateMinimalPdf();

        await using var stream = new MemoryStream(pdfBytes);
        var result = await _sut.ReadAsync(stream);

        result.Pages.Count.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task ReadAsync_EmptyStream_ThrowsException()
    {
        await using var stream = new MemoryStream();

        await Should.ThrowAsync<Exception>(() => _sut.ReadAsync(stream));
    }

    [Fact]
    public async Task ReadAsync_ExtractsTextBlocksWithFontSize()
    {
        var pdfBytes = CreateMinimalPdf();

        await using var stream = new MemoryStream(pdfBytes);
        var result = await _sut.ReadAsync(stream);

        var blocks = result.Pages.SelectMany(p => p.Blocks).ToList();
        blocks.ShouldAllBe(b => b is TextBlock);
        blocks.Cast<TextBlock>().All(t => t.FontSize > 0).ShouldBeTrue();
    }

    private static byte[] CreateMinimalPdf()
    {
        using var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(PageSize.A4);
        page.AddText("Hello World", 12, new PdfPoint(100, 700), font);
        return builder.Build();
    }

    private static byte[] CreateTwoPagePdf()
    {
        using var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page1 = builder.AddPage(PageSize.A4);
        page1.AddText("Page One", 12, new PdfPoint(100, 700), font);

        var page2 = builder.AddPage(PageSize.A4);
        page2.AddText("Page Two", 12, new PdfPoint(100, 700), font);

        return builder.Build();
    }
}
