namespace MarkdownRAG.Models;

public record ProcessingLog
{
    public required string FileName { get; init; }
    public required string FilePath { get; init; }
    public required long FileSize { get; init; }
    public required DateTime FileCreationTime { get; init; }
    public required string FileHash { get; init; }
    public required int ChunkCount { get; init; }

}
