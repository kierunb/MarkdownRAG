namespace MarkdownRAG.Models;

public record DocumentChunk
{
    public required string ChunkId { get; init; }
    public required string Chunk { get; init; }
    public required string Title { get; init; } // needed to get citation title and URL, retrieved by the agent
    public required string Url { get; init; } // needed to get citation title and URL, retrieved by the agent
    public required string Category { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required ReadOnlyMemory<float> TextVector { get; init; }

    //public Dictionary<string, string> CustomMetadata { get; init; } = [];
}
