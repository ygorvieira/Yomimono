using System.Text;
using Yomimono.Core.Interfaces;
using Yomimono.Core.Models;

namespace Yomimono.Core.Analysis;

public class ContentAnalyzer : IContentAnalyzer
{
    private const double HeadingFontSizeThreshold = 14.0;
    private const double Level1MinFontSize = 24.0;
    private const double Level2MinFontSize = 20.0;
    private const double Level3MinFontSize = 16.0;

    public StructuredDocument Analyze(RawDocument raw)
    {
        ArgumentNullException.ThrowIfNull(raw);

        var chapters = BuildChapters(raw.Pages);
        return new StructuredDocument(raw.Metadata, chapters);
    }

    private static IReadOnlyList<Chapter> BuildChapters(IReadOnlyList<RawPage> pages)
    {
        if (pages.Count == 0)
            return [new Chapter("Untitled", Array.Empty<StructuredBlock>())];

        var chapters = new List<Chapter>();
        var currentBlocks = new List<StructuredBlock>();
        var currentTitle = "Chapter 1";
        var textBuffer = new StringBuilder();

        foreach (var page in pages)
        {
            foreach (var block in page.Blocks)
            {
                switch (block)
                {
                    case TextBlock t when t.IsHeading || t.FontSize >= HeadingFontSizeThreshold:
                        FlushTextBuffer(textBuffer, currentBlocks);
                        if (currentBlocks.Count > 0)
                        {
                            chapters.Add(new Chapter(currentTitle, currentBlocks.ToArray()));
                            currentBlocks.Clear();
                        }
                        currentTitle = t.Text;
                        break;

                    case TextBlock t:
                        if (textBuffer.Length > 0)
                            textBuffer.Append(' ');
                        textBuffer.Append(t.Text);
                        break;

                    case ParagraphBreakBlock:
                        FlushTextBuffer(textBuffer, currentBlocks);
                        break;

                    case ImageBlock img:
                        FlushTextBuffer(textBuffer, currentBlocks);
                        currentBlocks.Add(new Image(img.Data, img.MimeType, string.Empty));
                        break;
                }
            }
        }

        FlushTextBuffer(textBuffer, currentBlocks);

        if (currentBlocks.Count > 0)
            chapters.Add(new Chapter(currentTitle, currentBlocks.ToArray()));

        return chapters.Count > 0 ? chapters : [new Chapter("Untitled", Array.Empty<StructuredBlock>())];
    }

    private static void FlushTextBuffer(StringBuilder buffer, List<StructuredBlock> blocks)
    {
        if (buffer.Length == 0)
            return;

        blocks.Add(new Paragraph(buffer.ToString()));
        buffer.Clear();
    }
}
