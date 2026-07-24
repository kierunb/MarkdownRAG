
# Developer notes

## Architectural components

- Azure Foundry Projects
    - [Set up Microsoft Foundry resources](https://learn.microsoft.com/en-us/azure/foundry/tutorials/quickstart-create-foundry-resources?tabs=azurecli)
- Azure AI Search
    - [Azure AI Search overview](https://learn.microsoft.com/en-us/azure/search/search-what-is-azure-search)
    - [Azure AI Search vector search](https://learn.microsoft.com/en-us/azure/search/vector-search-overview)
    - [Semantic ranking in Azure AI Search](https://learn.microsoft.com/en-us/azure/search/semantic-search-overview)
- .NET 10 SDK
    - [Download .NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
    - [.NET Generic Host](https://learn.microsoft.com/en-us/dotnet/core/extensions/generic-host)

## Configuration and Deployment

### Prerequisities

- Azure Foundry Project
    - `Text Embedding 3 Large` model must be enabled in the Foundry project.
- Azure AI Search instance


Vectorizer enabled for a vector field is required for Foundry Agent to use vector or vector-hybrid search.

### Application Configuration

Application can be configured via environment variables or `appsettings.json` file, environment variables take precedence over `appsettings.json` file.
Refer to `appsettings.json` for an example of the configuration file.


#### Secrets (development)

```bash

dotnet user-secrets init
dotnet user-secrets set "AzureAISearch:Endpoint" ""
dotnet user-secrets set "AzureAISearch:ApiKey" ""
dotnet user-secrets set "AzureFoundry:Endpoint" ""
dotnet user-secrets set "AzureFoundry:ApiKey" ""

```

### Logging and File Logger

- [Logging in .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/overview?tabs=command-line)
- [FileLogger](https://github.com/adams85/filelogger)

### Application Deployment

```bash

dotnet publish -c Release
dotnet publish -c Release -o <target-folder>
dotnet publish -c Release --self-contained

```

More information: [dotnet publish](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-publish)

## Prompt Agent Prompts

Sample agent instruction to use with Azure AI Search tool configured.
More information: [Connect an Azure AI Search index to Foundry agents](https://learn.microsoft.com/en-us/azure/foundry/agents/how-to/tools/ai-search?tabs=prompt-agents%2Ckeys%2Cportal&pivots=csharp)

Version 1:
```text
You are a helpful assistant. 
You must always use Azure AI Search Tool.
```

Version 2:
```text
You are a helpful assistant. 
You must always provide citations for answers using the tool and render them as: `\u3010message_idx:search_idx\u2020source\u3011`.
```


## Documentation

### Chunking considerations

For **text-embedding-3-large** model, a practical chunk size is usually:
- ~400–800 tokens for general RAG
- Start at ~600 tokens with 10–20% overlap (e.g., 60–120 tokens)

### Azure Foundry Prompt Agent Citations

- In the search, an index containing "embedding", "token", "category", "title", and "url" fields is used.
- The last two fields are needed to get citation title and URL, which the agent retrieves.
- [Connect an Azure AI Search index to Foundry agents](https://learn.microsoft.com/en-us/azure/foundry/agents/how-to/tools/ai-search?tabs=prompt-agents%2Ckeys%2Cportal&pivots=csharp)

### Microsoft Foundry

- [Connect an Azure AI Search index to Foundry Prompt Agents](https://learn.microsoft.com/en-us/azure/foundry/agents/how-to/tools/ai-search?tabs=prompt-agents%2Ckeys%2Cportal&pivots=python)
- [Foundry samples - hosted agents](https://github.com/microsoft-foundry/foundry-samples/tree/main/samples/csharp/hosted-agents)



### Azure AI Search

- [Azure Search .NET samples](https://github.com/Azure-Samples/azure-search-dotnet-samples/tree/main)
- [Vector Search sample](https://github.com/Azure/azure-sdk-for-net/blob/main/sdk/search/Azure.Search.Documents/samples/Sample07_VectorSearch.md)
- [Vector Search Using Vectorizable Text Query](https://github.com/Azure/azure-sdk-for-net/blob/main/sdk/search/Azure.Search.Documents/samples/Sample07_VectorSearch_UsingVectorizableTextQuery.md#vector-search-using-vectorizable-text-query)

### Other

- [Production RAG with Semantic Kernel: Patterns, Chunking, and Retrieval Strategies](https://dev.to/bspann/production-rag-with-semantic-kernel-patterns-chunking-and-retrieval-strategies-50j7)