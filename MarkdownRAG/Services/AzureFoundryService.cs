using Azure;
using Azure.AI.OpenAI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MarkdownRAG.Services;

public class AzureFoundryService
{
    private readonly string _endpoint;
    private readonly string _key;
    private readonly string _chatModel;
    private readonly string _embeddingModel;
    private readonly IConfiguration _config;
    private readonly ILogger<AzureFoundryService> _logger;
    private readonly AzureOpenAIClient _openAIClient;

    public AzureFoundryService(IConfiguration config, ILogger<AzureFoundryService> logger)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(
            config["AzureFoundry:Endpoint"],
            "Azure Foundry endpoint is not configured."
        );
        ArgumentNullException.ThrowIfNullOrEmpty(
            config["AzureFoundry:ApiKey"],
            "Azure Foundry key is not configured."
        );
        ArgumentNullException.ThrowIfNullOrEmpty(
            config["AzureFoundry:ChatModel"],
            "Azure Foundry chat model is not configured."
        );
        ArgumentNullException.ThrowIfNullOrEmpty(
            config["AzureFoundry:EmbeddingModel"],
            "Azure Foundry embedding model is not configured."
        );

        _endpoint = config["AzureFoundry:Endpoint"]!;
        _key = config["AzureFoundry:ApiKey"]!;
        _chatModel = config["AzureFoundry:ChatModel"]!;
        _embeddingModel = config["AzureFoundry:EmbeddingModel"]!;

        _openAIClient = new(new Uri(_endpoint), new AzureKeyCredential(_key));

        _config = config;
        _logger = logger;
    }

    public IEmbeddingGenerator<string, Embedding<float>> GetEmbeddingGenerator()
    {
        return _openAIClient.GetEmbeddingClient(_embeddingModel).AsIEmbeddingGenerator();
    }

    public IChatClient GetChatClient()
    {
        return _openAIClient.GetChatClient(_chatModel).AsIChatClient();
    }
}
