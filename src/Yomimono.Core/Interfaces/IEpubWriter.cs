using Yomimono.Core.Models;

namespace Yomimono.Core.Interfaces;

public interface IEpubWriter
{
    Task WriteAsync(EpubDocument document, Stream outputStream, CancellationToken cancellationToken = default);
}
