using Azure.AI.Projects;
using Azure.AI.Projects.Agents;
using Azure.AI.Extensions.OpenAI;
using Azure.Identity;
using OpenAI.Responses;

#pragma warning disable OPENAI001

const string endpoint = "https://ai-foundry-gs-project-resource.services.ai.azure.com/api/projects/ai-foundry-gs-project";

CreateAgent(endpoint);

//AskAgent(endpoint);

static void AskAgent(string endpoint)
{
    const string agentName = "SearchAgent1";
    const string agentVersion = "2";

    // Connect to your project using the endpoint from your project page
    // The AzureCliCredential will use your logged-in Azure CLI identity, make sure to run `az login` first
    AIProjectClient projectClient = new(endpoint: new Uri(endpoint), tokenProvider: new AzureCliCredential());

    AgentReference agentReference = new(name: agentName, version: agentVersion);
    ProjectResponsesClient responseClient = projectClient.GetProjectOpenAIClient().GetProjectResponsesClientForAgent(agentReference);
    // Use the agent to generate a response
    ResponseResult response = responseClient.CreateResponse(
        "Jakie dokumenty powinien posiadać dostawca gaz-system?"
    );

    // In the search, an index containing "embedding", "token", "category", "title", and "url" fields is used.
    // The last two fields are needed to get citation title and URL, which the agent retrieves.
    // To get the reference, you need to parse the output items.
    string result = "";
    foreach (ResponseItem item in response.OutputItems)
    {
        if (item is MessageResponseItem messageItem)
        {
            foreach (ResponseContentPart content in messageItem.Content)
            {
                foreach (ResponseMessageAnnotation annotation in content.OutputTextAnnotations)
                {
                    if (annotation is UriCitationMessageAnnotation uriAnnotation)
                    {
                        result = $" [{uriAnnotation.Title}]({uriAnnotation.Uri})";
                    }
                }
            }
        }
    }

    Console.WriteLine($"{response.GetOutputText()}{result}");
}

static void CreateAgent(string endpoint)
{
    var searchConnectionName = "aisearchbky0ehfl";
    var searchIndexName = "knowledge-base";

    // Create project client to call Foundry API
    AIProjectClient projectClient = new(
        endpoint: new Uri(endpoint),
        tokenProvider: new AzureCliCredential());

    // Resolve the project connection ID from the connection name.
    AIProjectConnection aiSearchConnection = projectClient.Connections.GetConnection(connectionName: searchConnectionName);

    // Create an AzureAISearchToolIndex object that defines the index and the search parameters.
    AzureAISearchToolIndex index = new()
    {
        ProjectConnectionId = aiSearchConnection.Id,
        IndexName = searchIndexName,
        TopK = 5,
        Filter = "",
        QueryType = AzureAISearchQueryType.VectorSimpleHybrid
    };

    string agentName = "AgentWithAzureAISearch";

    // Create the agent definition with the Azure AI Search tool.
    DeclarativeAgentDefinition agentDefinition = new(model: "gpt-5.4-mini")
    {
        Instructions = "You are a helpful assistant. You must always use Azure AI Search Tool.",
        Tools = { new AzureAISearchTool(new AzureAISearchToolOptions(indexes: [index])) }
    };

    // Create the agent version with the agent definition.
    var agentVersion = projectClient.AgentAdministrationClient.CreateAgentVersion(
        agentName: agentName,
        options: new(agentDefinition));

    Console.WriteLine($"Agent {agentName} created.");

}
