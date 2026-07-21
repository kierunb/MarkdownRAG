# MarkdownRAG

MarkdownRAG is a .NET 10 console application that prepares Markdown documents for retrieval-augmented generation (RAG).

The application:

1. Reads Markdown files from a configured directory.
2. Splits the content into overlapping text chunks.
3. Generates embeddings using an Azure Foundry embedding model.
4. Creates or updates an Azure AI Search vector index.
5. Uploads the document chunks and metadata to Azure AI Search.
6. Removes previously indexed chunks for files being reprocessed.

The indexed metadata includes the document title, URL, category, creation date, text content, and vector embedding. The resulting Azure AI Search index can be connected to Microsoft Foundry agents to provide grounded responses with citations.

## Requirements

- .NET 10 SDK
- Azure AI Search
- Microsoft Foundry or Azure OpenAI embedding deployment
- Access to a directory containing Markdown files

## Configuration

Configuration can be provided through `appsettings.json`, environment variables, or .NET user secrets. User secrets are recommended for credentials.

Important settings include:

- `AzureAISearch:Endpoint`
- `AzureAISearch:ApiKey`
- `AzureAISearch:IndexName`
- `AzureFoundry:Endpoint`
- `AzureFoundry:ApiKey`
- `AzureFoundry:EmbeddingModel`
- `AzureFoundry:EmbeddingModelDimension`
- `MarkdownFolder`