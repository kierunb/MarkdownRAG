namespace MarkdownRAG.Models;

public record DocumentChunk
{
    public required string chunk_id { get; init; }

    public required string chunk { get; init; }
    public required string title { get; init; } // needed to get citation title and URL, retrieved by the agent
    public required string url { get; init; } // needed to get citation title and URL, retrieved by the agent
    public required string category { get; init; }
    public required DateTime createdAt { get; init; }
    public required ReadOnlyMemory<float> text_vector { get; init; }

    //public Dictionary<string, string> CustomMetadata { get; init; } = [];
}
