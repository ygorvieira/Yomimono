using Yomimono.Core.Models;

namespace Yomimono.Core.Interfaces;

public interface IContentAnalyzer
{
    StructuredDocument Analyze(RawDocument raw);
}
