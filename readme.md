# MarkdownRAG

MarkdownRAG is a .NET 10 console application that turns a directory of Markdown files into a vector-searchable knowledge base. It is intended as an ingestion step for retrieval-augmented generation (RAG) applications and Microsoft Foundry agents.

The application reads Markdown documents, splits them into overlapping Markdown-aware chunks, generates an embedding for each chunk, and stores the chunks and their metadata in Azure AI Search. A Foundry agent or another RAG application can then use the index to retrieve relevant content and return citations.

## Features

- Recursively discovers `.md` files in the configured folder.
- Skips empty Markdown files while continuing to process the remaining files.
- Splits content on Markdown paragraphs using a maximum of 500 tokens per chunk and 50 overlapping tokens between chunks.
- Generates embeddings through the `Microsoft.Extensions.AI` abstraction and an Azure Foundry/Azure OpenAI embedding deployment.
- Creates the Azure AI Search index when it does not already exist and configures it for vector and semantic search.
- Uses an HNSW vector-search algorithm and an Azure OpenAI vectorizer configuration.
- Uploads each document chunk with searchable text and citation metadata.
- Deletes existing chunks for a file before re-indexing that file, preventing stale chunks from remaining in the index.
- Writes structured application logs to date-based files under `app-logs`.
- Writes a dated JSON processing report under `processing-logs`, including file details, SHA-256 content hashes, and chunk counts.
- Uses the .NET Generic Host for dependency injection, configuration, and logging.
- Supports publish-ready-to-run and single-file deployment through the project configuration.

## Processing workflow

For each run, MarkdownRAG performs the following operations:

1. Loads configuration from `appsettings.json`, environment variables, and user secrets.
2. Validates the Azure AI Search index name and Markdown folder.
3. Checks for the configured Azure AI Search index and creates or updates it if necessary.
4. Recursively finds Markdown files under `MarkdownFolder`.
5. Removes existing indexed chunks whose title matches the file name.
6. Splits the file into overlapping chunks and generates an embedding for every chunk.
7. Uploads the chunks to Azure AI Search.
8. Saves processing metadata and reports successful, failed, and skipped files in the application log.

Processing errors are logged per file so that one failed document does not prevent the other documents from being processed.

## Azure AI Search index

The index is created with the following fields:

| Field | Purpose | Search behavior |
| --- | --- | --- |
| `ChunkId` | Unique chunk identifier | Key and filterable |
| `Chunk` | Chunk text from the Markdown file | Searchable and semantic content field |
| `Title` | Source file name | Searchable, filterable, sortable, and semantic title field |
| `Url` | Citation URL metadata | Searchable, filterable, and sortable |
| `CreatedAt` | Source file creation time | Filterable and sortable |
| `Category` | Document category | Filterable and sortable |
| `TextVector` | Embedding generated for the chunk | Vector field using the configured dimension |

The vector search profile uses HNSW, and the semantic search configuration uses `Title` as the title field and `Chunk` as the content field. The configured embedding dimension must match the selected embedding deployment. The default configuration is 3,072 dimensions for `text-embedding-3-large`.

## Requirements

- .NET 10 SDK
- An Azure AI Search service with permission to create indexes and upload/delete documents
- An Azure Foundry or Azure OpenAI endpoint with an embedding deployment
- An input directory containing Markdown files
- API keys for the configured services (the current implementation uses API-key authentication)

## Configuration

Configuration can be provided through `appsettings.json`, environment variables, or .NET user secrets. Do not commit API keys to source control. The checked-in `appsettings.json` contains the non-secret defaults and placeholders:

```json
{
  "AzureAISearch": {
	"Endpoint": "https://<search-service>.search.windows.net",
	"ApiKey": "<search-api-key>",
	"IndexName": "knowledge-base"
  },
  "AzureFoundry": {
	"Endpoint": "https://<foundry-or-openai-endpoint>",
	"ApiKey": "<foundry-or-openai-api-key>",
	"EmbeddingModel": "text-embedding-3-large",
	"EmbeddingModelDimension": 3072,
	"ChatModel": "gpt-5.4"
  },
  "MarkdownFolder": "D:\\data\\markdown"
}
```

The equivalent environment variable names use the .NET configuration convention with double underscores:

```text
AzureAISearch__Endpoint
AzureAISearch__ApiKey
AzureAISearch__IndexName
AzureFoundry__Endpoint
AzureFoundry__ApiKey
AzureFoundry__EmbeddingModel
AzureFoundry__EmbeddingModelDimension
AzureFoundry__ChatModel
MarkdownFolder
```

### Using .NET user secrets

From the repository root, set the secret values for local development:

```powershell
dotnet user-secrets set "AzureAISearch:Endpoint" "https://<search-service>.search.windows.net" --project .\MarkdownRAG\MarkdownRAG.csproj
dotnet user-secrets set "AzureAISearch:ApiKey" "<search-api-key>" --project .\MarkdownRAG\MarkdownRAG.csproj
dotnet user-secrets set "AzureFoundry:Endpoint" "https://<foundry-or-openai-endpoint>" --project .\MarkdownRAG\MarkdownRAG.csproj
dotnet user-secrets set "AzureFoundry:ApiKey" "<foundry-or-openai-api-key>" --project .\MarkdownRAG\MarkdownRAG.csproj
```

Set `AzureAISearch:IndexName`, `AzureFoundry:EmbeddingModel`, `AzureFoundry:EmbeddingModelDimension`, and `MarkdownFolder` in `appsettings.json`, environment variables, or user secrets as appropriate for the environment.

## Run locally

1. Install the .NET 10 SDK.
2. Create or select an Azure AI Search service and an embedding deployment.
3. Configure the required settings using user secrets or environment variables.
4. Place Markdown files in the configured `MarkdownFolder`.
5. Run the ingestion application:

```powershell
dotnet run --project .\MarkdownRAG\MarkdownRAG.csproj
```

The application exits after the ingestion run completes. The generated `app-logs` and `processing-logs` directories are created relative to the application content root.

## Build and publish

Build the project with:

```powershell
dotnet build .\MarkdownRAG\MarkdownRAG.csproj
```

The project is configured for ReadyToRun and single-file publishing. A framework-dependent publish can be created with:

```powershell
dotnet publish .\MarkdownRAG\MarkdownRAG.csproj -c Release
```

## Project structure

| Path | Responsibility |
| --- | --- |
| `MarkdownRAG/Program.cs` | Host setup and end-to-end ingestion orchestration |
| `MarkdownRAG/Services/MarkdownChunker.cs` | Markdown splitting and embedding generation |
| `MarkdownRAG/Services/AzureFoundryService.cs` | Azure Foundry/Azure OpenAI embedding and chat client creation |
| `MarkdownRAG/Services/AzureAiSearchService.cs` | Index management, upload, and replacement cleanup |
| `MarkdownRAG/Services/ProcessingLogService.cs` | JSON processing report generation |
| `MarkdownRAG/Services/HashService.cs` | SHA-256 content hash generation |
| `MarkdownRAG/Models/DocumentChunk.cs` | Search document and citation metadata contract |

## Current limitations

- Re-indexing identifies source documents by file name (`Title`), so file names should be unique within the input tree.
- The generated `Url` is currently a placeholder based on the file name and should be replaced with the real document URL before using citations in production.
- `Category` is currently set to `default`; category extraction from paths or front matter is not implemented.
- The chat client is available in `AzureFoundryService`, but this console application currently performs ingestion only; querying and answer generation are handled by a downstream agent or application.
- The current implementation uses API-key authentication rather than managed identity or Microsoft Entra ID.
