namespace Yomimono.Core.Models;

public abstract record StructuredBlock;

public record Paragraph(string Text) : StructuredBlock;

public record Heading(string Text, int Level) : StructuredBlock;

public record Image(byte[] Data, string MimeType, string AltText) : StructuredBlock;
