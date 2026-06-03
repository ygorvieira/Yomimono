using Shouldly;
using Yomimono.Core.Analysis;
using Yomimono.Core.Models;

namespace Yomimono.Tests.Core;

public class ContentAnalyzerTests
{
    private readonly ContentAnalyzer _sut = new();

    [Fact]
    public void Analyze_WithNullRaw_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => _sut.Analyze(null!));
    }

    [Fact]
    public void Analyze_WithEmptyPages_ReturnsUntitledChapter()
    {
        var raw = new RawDocument(
            new DocumentMetadata("Test", "Author", "en"),
            []);

        var result = _sut.Analyze(raw);

        result.Chapters.Count.ShouldBe(1);
        result.Chapters[0].Title.ShouldBe("Untitled");
    }

    [Fact]
    public void Analyze_Heading_CreatesChapterBreak()
    {
        var page = new RawPage(1, new List<ContentBlock>
        {
            new TextBlock("Chapter 1", 24, true, false, true),
            new TextBlock("Some content", 12, false, false, false),
            new TextBlock("Chapter 2", 24, true, false, true),
            new TextBlock("More content", 12, false, false, false),
        });

        var raw = new RawDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [page]);

        var result = _sut.Analyze(raw);

        result.Chapters.Count.ShouldBe(2);
        result.Chapters[0].Title.ShouldBe("Chapter 1");
        result.Chapters[1].Title.ShouldBe("Chapter 2");
    }

    [Fact]
    public void Analyze_ParagraphBreak_SplitsTextIntoMultipleParagraphs()
    {
        var page = new RawPage(1, new List<ContentBlock>
        {
            new TextBlock("First paragraph line one", 12, false, false, false),
            new TextBlock("First paragraph line two", 12, false, false, false),
            new ParagraphBreakBlock(),
            new TextBlock("Second paragraph line one", 12, false, false, false),
            new TextBlock("Second paragraph line two", 12, false, false, false),
        });

        var raw = new RawDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [page]);

        var result = _sut.Analyze(raw);

        result.Chapters[0].Blocks.Count.ShouldBe(2);
        ((Paragraph)result.Chapters[0].Blocks[0]).Text.ShouldStartWith("First paragraph");
        ((Paragraph)result.Chapters[0].Blocks[1]).Text.ShouldStartWith("Second paragraph");
    }

    [Fact]
    public void Analyze_TextBetweenHeadings_DoesNotMergeAcrossParagraphBreaks()
    {
        var page = new RawPage(1, new List<ContentBlock>
        {
            new TextBlock("Chapter 1", 24, true, false, true),
            new TextBlock("Paragraph one", 12, false, false, false),
            new ParagraphBreakBlock(),
            new TextBlock("Paragraph two", 12, false, false, false),
            new TextBlock("continues", 12, false, false, false),
            new ParagraphBreakBlock(),
            new TextBlock("Paragraph three", 12, false, false, false),
        });

        var raw = new RawDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [page]);

        var result = _sut.Analyze(raw);

        result.Chapters.Count.ShouldBe(1);
        result.Chapters[0].Blocks.Count.ShouldBe(3);
        ((Paragraph)result.Chapters[0].Blocks[0]).Text.ShouldBe("Paragraph one");
        ((Paragraph)result.Chapters[0].Blocks[1]).Text.ShouldBe("Paragraph two continues");
        ((Paragraph)result.Chapters[0].Blocks[2]).Text.ShouldBe("Paragraph three");
    }

    [Fact]
    public void Analyze_Image_FlushesTextBeforeImage()
    {
        var page = new RawPage(1, new List<ContentBlock>
        {
            new TextBlock("Some", 12, false, false, false),
            new TextBlock("text", 12, false, false, false),
            new ImageBlock([0x01, 0x02], "image/png", 100, 200),
        });

        var raw = new RawDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [page]);

        var result = _sut.Analyze(raw);

        result.Chapters[0].Blocks.Count.ShouldBe(2);
        ((Paragraph)result.Chapters[0].Blocks[0]).Text.ShouldBe("Some text");
        result.Chapters[0].Blocks[1].ShouldBeOfType<Image>();
    }

    [Fact]
    public void Analyze_MultiplePages_AccumulatesTextAndParagraphBreaks()
    {
        var pages = new[]
        {
            new RawPage(1, new List<ContentBlock>
            {
                new TextBlock("Chapter 1", 24, true, false, true),
                new TextBlock("Line 1", 12, false, false, false),
                new ParagraphBreakBlock(),
            }),
            new RawPage(2, new List<ContentBlock>
            {
                new TextBlock("Line 2", 12, false, false, false),
            }),
        };

        var raw = new RawDocument(
            new DocumentMetadata("Test", "Author", "en"),
            pages);

        var result = _sut.Analyze(raw);

        result.Chapters.Count.ShouldBe(1);
        result.Chapters[0].Blocks.Count.ShouldBe(2);
        ((Paragraph)result.Chapters[0].Blocks[0]).Text.ShouldBe("Line 1");
        ((Paragraph)result.Chapters[0].Blocks[1]).Text.ShouldBe("Line 2");
    }

    [Fact]
    public void Analyze_WithoutParagraphBreaks_ConsecutiveTextMerges()
    {
        var page = new RawPage(1, new List<ContentBlock>
        {
            new TextBlock("Hello", 12, false, false, false),
            new TextBlock("World", 12, false, false, false),
        });

        var raw = new RawDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [page]);

        var result = _sut.Analyze(raw);

        result.Chapters[0].Blocks.Count.ShouldBe(1);
        ((Paragraph)result.Chapters[0].Blocks[0]).Text.ShouldBe("Hello World");
    }

    [Fact]
    public void Analyze_SkipEmptyChapter_WhenOnlyBreakBlocks()
    {
        var page = new RawPage(1, new List<ContentBlock>
        {
            new ParagraphBreakBlock(),
            new TextBlock("Content", 12, false, false, false),
        });

        var raw = new RawDocument(
            new DocumentMetadata("Test", "Author", "en"),
            [page]);

        var result = _sut.Analyze(raw);

        result.Chapters.Count.ShouldBe(1);
        result.Chapters[0].Blocks.Count.ShouldBe(1);
    }
}
