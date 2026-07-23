using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using Azure.Search.Documents.Models;
using MarkdownRAG.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MarkdownRAG.Services;

public class AzureAiSearchService
{
    private readonly string _endpoint;
    private readonly string _apiKey;
    private readonly SearchIndexClient _indexClient;
    private readonly IConfiguration _config;
    private readonly ILogger<AzureAiSearchService> _logger;

    public AzureAiSearchService(IConfiguration config, ILogger<AzureAiSearchService> logger)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(
            config["AzureAISearch:Endpoint"],
            "Azure AI Search endpoint is not configured."
        );
        ArgumentNullException.ThrowIfNullOrEmpty(
            config["AzureAISearch:ApiKey"],
            "Azure AI Search API key is not configured."
        );

        _endpoint = config["AzureAISearch:Endpoint"]!;
        _apiKey = config["AzureAISearch:ApiKey"]!;
        _indexClient = new SearchIndexClient(new Uri(_endpoint), new AzureKeyCredential(_apiKey));
        _config = config;
        _logger = logger;
    }

    public async Task CreateOrUpdateVectorIndexAsync(string indexName)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(
            _config["AzureFoundry:Endpoint"],
            "Azure Foundry endpoint 'AzureFoundry:Endpoint' is not configured."
        );
        ArgumentNullException.ThrowIfNullOrEmpty(
            _config["AzureFoundry:ApiKey"],
            "Azure Foundry API key 'AzureFoundry:ApiKey' is not configured."
        );
        ArgumentNullException.ThrowIfNullOrEmpty(
            _config["AzureFoundry:EmbeddingModelDimension"],
            "Azure Foundry embedding model dimension 'AzureFoundry:EmbeddingModelDimension' is not configured."
        );

        _logger.LogInformation("Creating or updating vector index '{IndexName}'...", indexName);

        int modelDimensions = _config.GetValue<int>("AzureFoundry:EmbeddingModelDimension");
        string vectorSearchProfileName = "vector-profile";
        string vectorSearchHnswConfig = "hsnw-vector-config";
        string vectorizerName = "text-embedding-3-large";
        string semanticSearchConfig = "semantic-config";


        SearchIndex searchIndex = new(indexName)
        {
            Fields =
            {
                new SearchableField(nameof(DocumentChunk.ChunkId))
                {
                    IsKey = true,
                    IsFilterable = true,
                },
                new SearchableField(nameof(DocumentChunk.Chunk)),
                new SearchableField(nameof(DocumentChunk.Title))
                {
                    IsFilterable = true,
                    IsSortable = true,
                },
                new SearchableField(nameof(DocumentChunk.Url))
                {
                    IsFilterable = true,
                    IsSortable = true,
                },
                new SimpleField(nameof(DocumentChunk.CreatedAt), SearchFieldDataType.DateTimeOffset)
                {
                    IsFilterable = true,
                    IsSortable = true,
                },
                new SimpleField(nameof(DocumentChunk.Category), SearchFieldDataType.String)
                {
                    IsFilterable = true,
                    IsSortable = true,
                },

                new VectorSearchField(
                    nameof(DocumentChunk.TextVector),
                    modelDimensions,
                    vectorSearchProfileName
                ),
            },
            VectorSearch = new()
            {
                Profiles =
                {
                    new VectorSearchProfile(vectorSearchProfileName, vectorSearchHnswConfig)
                    {
                        VectorizerName = vectorizerName
                    },
                },
                Algorithms = { new HnswAlgorithmConfiguration(vectorSearchHnswConfig) },
                Vectorizers =
                {
                    new AzureOpenAIVectorizer(vectorizerName)
                    {
                        Parameters  = new AzureOpenAIVectorizerParameters()
                        {
                            ResourceUri = new Uri(_config["AzureFoundry:Endpoint"]!),
                            ApiKey = _config["AzureFoundry:ApiKey"]!,
                            DeploymentName = _config["AzureFoundry:EmbeddingModel"]!,
                            ModelName = AzureOpenAIModelName.TextEmbedding3Large
                        }
                    }
                }
            },
            SemanticSearch = new()
            {
                Configurations =
                        {
                           new SemanticConfiguration(semanticSearchConfig, new()
                           {
                                TitleField = new SemanticField(nameof(DocumentChunk.Title)),
                                ContentFields =
                                {
                                    new SemanticField(nameof(DocumentChunk.Chunk))
                                },
                           })

                    },
            },
        };

        await _indexClient.CreateOrUpdateIndexAsync(searchIndex);
        _logger.LogInformation(
            "Created or updated Azure AI Search index '{IndexName}' with vector search configuration.",
            indexName
        );
    }

    public async Task UploadDocumentChunksAsync(
        IEnumerable<DocumentChunk> documentChunks,
        string indexName
    )
    {
        SearchClient searchClient = new(
            new Uri(_endpoint),
            indexName,
            new AzureKeyCredential(_apiKey)
        );
        _logger.LogInformation(
            "Uploading {Count} document chunks to Azure AI Search index '{IndexName}'",
            documentChunks.Count(),
            indexName
        );

        IndexDocumentsResult result = await searchClient.IndexDocumentsAsync(
            IndexDocumentsBatch.Upload(documentChunks)
        );

        _logger.LogInformation(
            "Uploaded {Count} document chunks to Azure AI Search.",
            documentChunks.Count()
        );
    }

    public async Task DeleteDocumentsForFileNameAsync(string fileName, string indexName)
    {
        SearchClient searchClient = new(
            new Uri(_endpoint),
            indexName,
            new AzureKeyCredential(_apiKey)
        );

        _logger.LogInformation(
            "Deleting documents for file name '{FileName}' from Azure AI Search index '{IndexName}'",
            fileName,
            indexName
        );

        var documentCount = await searchClient.GetDocumentCountAsync();

        if (documentCount == 0)
        {
            _logger.LogInformation(
                "No documents found in index '{IndexName}' to delete for file name '{FileName}'",
                indexName,
                fileName
            );
            return;
        }

        var searchResult = await searchClient.SearchAsync<DocumentChunk>(
            "*",
            new SearchOptions
            {
                Filter = $"{nameof(DocumentChunk.Title)} eq '{fileName}'",
                Size = 1000, // Adjust the size as needed, limit up to 1000 per batch or 16 MB
            }
        );

        // get key values of the documents to delete
        var documentKeysToDelete = new List<string>();
        searchResult
            .Value.GetResults()
            .ToList()
            .ForEach(result =>
            {
                documentKeysToDelete.Add(result.Document.ChunkId);
            });

        if (documentKeysToDelete.Count == 0)
        {
            _logger.LogInformation(
                "No documents found in index '{IndexName}' to delete for file name '{FileName}'",
                indexName,
                fileName
            );
            return;
        }

        var batch = IndexDocumentsBatch.Delete(
            nameof(DocumentChunk.ChunkId),
            documentKeysToDelete
        );
        IndexDocumentsResult result = await searchClient.IndexDocumentsAsync(batch);
        _logger.LogInformation(
            "Deleted {Count} documents for file name '{FileName}' from Azure AI Search index '{IndexName}'",
            documentKeysToDelete.Count,
            fileName,
            indexName
        );
    }

    public async Task<bool> IndexExistsAsync(string indexName)
    {
        return await _indexClient.GetIndexesAsync().AnyAsync(index => index.Name == indexName);
    }

    public async Task DeleteIndexAsync(string indexName)
    {
        _logger.LogInformation("Deleting Azure AI Search index '{IndexName}'", indexName);
        try
        {
            await _indexClient.DeleteIndexAsync(indexName: indexName, cancellationToken: default);
            _logger.LogInformation("Deleted Azure AI Search index '{IndexName}'", indexName);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error deleting Azure AI Search index '{IndexName}' or index does not exist.",
                indexName
            );
        }
    }
}
