using System.IO.Compression;
using Yomimono.Core.Interfaces;
using Yomimono.Core.Models;

namespace Yomimono.Core.Epub;

public class EpubWriter : IEpubWriter
{
    private static readonly byte[] MimetypeBytes = "application/epub+zip"u8.ToArray();

    public async Task WriteAsync(EpubDocument document, Stream outputStream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(outputStream);

        var archive = new ZipArchive(outputStream, ZipArchiveMode.Create, leaveOpen: true);

        await using (archive.ConfigureAwait(false))
        {
            WriteMimetypeEntry(archive);

            foreach (var resource in document.Resources)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (resource.Path == "mimetype")
                    continue;

                var entry = archive.CreateEntry(resource.Path, CompressionLevel.Optimal);
                await using var entryStream = entry.Open();
                await entryStream.WriteAsync(resource.Data, cancellationToken);
            }
        }
    }

    private static void WriteMimetypeEntry(ZipArchive archive)
    {
        var entry = archive.CreateEntry("mimetype", CompressionLevel.NoCompression);
        using var stream = entry.Open();
        stream.Write(MimetypeBytes, 0, MimetypeBytes.Length);
    }
}
