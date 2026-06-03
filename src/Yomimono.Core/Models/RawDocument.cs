namespace Yomimono.Core.Models;

public record RawDocument(DocumentMetadata Metadata, IReadOnlyList<RawPage> Pages);
