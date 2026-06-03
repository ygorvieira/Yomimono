namespace Yomimono.Core.Models;

public record StructuredDocument(DocumentMetadata Metadata, IReadOnlyList<Chapter> Chapters);
