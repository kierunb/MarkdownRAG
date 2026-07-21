using MarkdownRAG.Models;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel.Text;

namespace MarkdownRAG.Services;

#pragma warning disable SKEXP0050 // Type is for evaluation purposes only and is subject to change or removal in future updates.

public class MarkdownChunker(IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator)
{
    public async Task<DocumentChunk[]> CreateDocumentChunks(
        string filePath,
        bool calculateEmbeddings = false
    )
    {
        var markdownContent = await File.ReadAllLinesAsync(filePath);

        if (!File.Exists(filePath))
            return [];

        var documentChunks = new List<DocumentChunk>();

        var chunks = TextChunker.SplitMarkdownParagraphs(
            lines: markdownContent,
            maxTokensPerParagraph: 500,
            overlapTokens: 50
        );

        List<Embedding<float>> embeddingsList = [];

        if (calculateEmbeddings)
        {
            // Generate embeddings for all chunks
            var embeddings = await embeddingGenerator.GenerateAsync(chunks);

            // Create document chunks with their corresponding embeddings
            embeddingsList = [.. embeddings];
        }

        string category = "default"; // TODO: Determine category based on file path or content

        for (int i = 0; i < chunks.Count; i++)
        {
            documentChunks.Add(
                new DocumentChunk
                {
                    chunk_id = Guid.NewGuid().ToString(),
                    chunk = chunks[i],
                    title = Path.GetFileName(filePath),
                    url = $"https://www.{Path.GetFileName(filePath)}.com", //TODO: Replace with actual URL if available
                    createdAt = new FileInfo(filePath).CreationTime,
                    category = category,
                    text_vector = calculateEmbeddings ? embeddingsList[i].Vector : null,
                }
            );
        }

        return [.. documentChunks];
    }
}
