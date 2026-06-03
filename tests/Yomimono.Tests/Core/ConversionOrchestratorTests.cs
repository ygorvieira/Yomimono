using NSubstitute;
using Shouldly;
using Yomimono.Core.Interfaces;
using Yomimono.Core.Models;
using Yomimono.Core.Services;

namespace Yomimono.Tests.Core;

public class ConversionOrchestratorTests
{
    private readonly IPdfReader _reader = Substitute.For<IPdfReader>();
    private readonly IContentAnalyzer _analyzer = Substitute.For<IContentAnalyzer>();
    private readonly IEpubBuilder _builder = Substitute.For<IEpubBuilder>();
    private readonly IEpubWriter _writer = Substitute.For<IEpubWriter>();
    private readonly ConversionOrchestrator _sut;

    public ConversionOrchestratorTests()
    {
        _sut = new ConversionOrchestrator(_reader, _analyzer, _builder, _writer);
    }

    [Fact]
    public async Task ConvertAsync_CallsAllStepsInOrder()
    {
        var pdfStream = new MemoryStream();
        var outputStream = new MemoryStream();
        var raw = new RawDocument(
            new DocumentMetadata("Test", "Author", "en"),
            []);
        var structured = new StructuredDocument(
            raw.Metadata,
            []);
        var epub = new EpubDocument(
            raw.Metadata,
            []);

        _reader.ReadAsync(pdfStream, Arg.Any<CancellationToken>()).Returns(raw);
        _analyzer.Analyze(raw).Returns(structured);
        _builder.BuildAsync(structured, Arg.Any<CancellationToken>()).Returns(epub);

        await _sut.ConvertAsync(pdfStream, outputStream);

        Received.InOrder(() =>
        {
            _reader.ReadAsync(pdfStream, Arg.Any<CancellationToken>());
            _analyzer.Analyze(raw);
            _builder.BuildAsync(structured, Arg.Any<CancellationToken>());
            _writer.WriteAsync(epub, outputStream, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task ConvertAsync_WithNullPdfStream_ThrowsArgumentNullException()
    {
        await Should.ThrowAsync<ArgumentNullException>(() =>
            _sut.ConvertAsync(null!, new MemoryStream()));
    }

    [Fact]
    public async Task ConvertAsync_WithNullOutputStream_ThrowsArgumentNullException()
    {
        var pdfStream = new MemoryStream([0x01, 0x02, 0x03]);

        await Should.ThrowAsync<ArgumentNullException>(() =>
            _sut.ConvertAsync(pdfStream, null!));
    }

    [Fact]
    public async Task ConvertAsync_PassesMetadataThroughPipeline()
    {
        var pdfStream = new MemoryStream();
        var outputStream = new MemoryStream();
        var metadata = new DocumentMetadata("Test Book", "John", "en");
        var raw = new RawDocument(metadata, Array.Empty<RawPage>());

        _reader.ReadAsync(pdfStream, Arg.Any<CancellationToken>()).Returns(raw);
        _analyzer.Analyze(raw).Returns(new StructuredDocument(metadata, Array.Empty<Chapter>()));
        _builder.BuildAsync(Arg.Any<StructuredDocument>(), Arg.Any<CancellationToken>())
            .Returns(new EpubDocument(metadata, Array.Empty<EpubResource>()));

        await _sut.ConvertAsync(pdfStream, outputStream);

        _analyzer.Received(1).Analyze(Arg.Is<RawDocument>(r => r.Metadata == metadata));
    }
}
