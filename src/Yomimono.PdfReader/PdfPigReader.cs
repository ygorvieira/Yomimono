using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using Yomimono.Core.Interfaces;
using Yomimono.Core.Models;

namespace Yomimono.PdfReader;

public class PdfPigReader : IPdfReader
{
    private const double ParagraphBreakRatio = 1.5;

    public Task<RawDocument> ReadAsync(Stream pdfStream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pdfStream);

        var pdf = PdfDocument.Open(pdfStream);
        var metadata = ExtractMetadata(pdf);
        var pages = ExtractPages(pdf);

        pdf.Dispose();
        return Task.FromResult(new RawDocument(metadata, pages));
    }

    private static DocumentMetadata ExtractMetadata(PdfDocument pdf)
    {
        var info = pdf.Information;
        return new DocumentMetadata(
            info.Title ?? "Untitled",
            info.Author ?? "Unknown",
            "en");
    }

    private static List<RawPage> ExtractPages(PdfDocument pdf)
    {
        var pages = new List<RawPage>();

        foreach (var page in pdf.GetPages())
        {
            var blocks = BuildPageBlocks(page);
            pages.Add(new RawPage(page.Number, blocks));
        }

        return pages;
    }

    private static List<ContentBlock> BuildPageBlocks(Page page)
    {
        var blocks = new List<ContentBlock>();
        var words = page.GetWords().Where(w => !string.IsNullOrWhiteSpace(w.Text)).ToList();

        if (words.Count == 0)
            return blocks;

        var lineWords = new List<Word> { words[0] };
        var lineBottom = GetLineBottom(words[0]);
        var lineHeight = GetLineHeight(words[0]);

        for (int i = 1; i < words.Count; i++)
        {
            var word = words[i];
            var wordBottom = GetLineBottom(word);
            var gap = lineBottom - wordBottom;

            if (gap > lineHeight * 0.3)
            {
                if (gap > lineHeight * ParagraphBreakRatio)
                    blocks.Add(new ParagraphBreakBlock());

                EmitLineTextBlock(lineWords, blocks);
                lineWords.Clear();
                lineWords.Add(word);
                lineBottom = wordBottom;
                lineHeight = GetLineHeight(word);
            }
            else
            {
                lineWords.Add(word);
                lineBottom = Math.Min(lineBottom, wordBottom);
                lineHeight = Math.Max(lineHeight, GetLineHeight(word));
            }
        }

        EmitLineTextBlock(lineWords, blocks);
        return blocks;
    }

    private static void EmitLineTextBlock(List<Word> words, List<ContentBlock> blocks)
    {
        if (words.Count == 0)
            return;

        var text = string.Join(" ", words.Select(w => w.Text));
        var avgPointSize = words.Average(w => GetAveragePointSize(w));
        var fontName = words[0].FontName?.ToLowerInvariant() ?? string.Empty;
        var isBold = fontName.Contains("bold");
        var isItalic = fontName.Contains("italic");

        blocks.Add(new TextBlock(text, avgPointSize, isBold, isItalic, false));
    }

    private static double GetLineBottom(Word word)
    {
        return word.Letters.Count > 0
            ? word.Letters.Min(l => l.Location.Y)
            : 0;
    }

    private static double GetLineHeight(Word word)
    {
        if (word.Letters.Count == 0)
            return 0;

        var minY = word.Letters.Min(l => l.Location.Y);
        var maxY = word.Letters.Max(l => l.BoundingBox.Top);
        return maxY - minY;
    }

    private static double GetAveragePointSize(Word word)
    {
        if (word.Letters.Count == 0)
            return 0;

        double total = 0;
        foreach (var letter in word.Letters)
            total += letter.PointSize;

        return total / word.Letters.Count;
    }
}
