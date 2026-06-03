namespace Yomimono.Core.Models;

public record EpubResource(string Path, byte[] Data, string MediaType);

public record EpubDocument(DocumentMetadata Metadata, IReadOnlyList<EpubResource> Resources);
