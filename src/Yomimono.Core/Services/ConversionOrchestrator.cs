using Yomimono.Core.Interfaces;

namespace Yomimono.Core.Services;

public class ConversionOrchestrator(
    IPdfReader reader,
    IContentAnalyzer analyzer,
    IEpubBuilder builder,
    IEpubWriter writer)
{
    private readonly IPdfReader _reader = reader ?? throw new ArgumentNullException(nameof(reader));
    private readonly IContentAnalyzer _analyzer = analyzer ?? throw new ArgumentNullException(nameof(analyzer));
    private readonly IEpubBuilder _builder = builder ?? throw new ArgumentNullException(nameof(builder));
    private readonly IEpubWriter _writer = writer ?? throw new ArgumentNullException(nameof(writer));

    public async Task ConvertAsync(Stream pdfStream, Stream outputStream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pdfStream);
        ArgumentNullException.ThrowIfNull(outputStream);

        var raw = await _reader.ReadAsync(pdfStream, cancellationToken);
        var structured = _analyzer.Analyze(raw);
        var epub = await _builder.BuildAsync(structured, cancellationToken);
        await _writer.WriteAsync(epub, outputStream, cancellationToken);
    }
}
