using Yomimono.Core.Models;

namespace Yomimono.Core.Interfaces;

public interface IEpubBuilder
{
    Task<EpubDocument> BuildAsync(StructuredDocument document, CancellationToken cancellationToken = default);
}
