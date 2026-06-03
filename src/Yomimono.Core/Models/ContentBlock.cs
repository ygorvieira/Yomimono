namespace Yomimono.Core.Models;

public abstract record ContentBlock;

public record TextBlock(string Text, double FontSize, bool IsBold, bool IsItalic, bool IsHeading) : ContentBlock;

public record ImageBlock(byte[] Data, string MimeType, int Width, int Height) : ContentBlock;

public record PageBreakBlock : ContentBlock;

public record ParagraphBreakBlock : ContentBlock;
