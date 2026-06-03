using Yomimono.Core.Models;

namespace Yomimono.Core.Interfaces;

public interface IPdfReader
{
    Task<RawDocument> ReadAsync(Stream pdfStream, CancellationToken cancellationToken = default);
}
