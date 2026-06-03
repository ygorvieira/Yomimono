namespace Yomimono.Core.Models;

public record RawPage(int Number, IReadOnlyList<ContentBlock> Blocks);
