using Azure.AI.Projects;
using Azure.AI.Projects.Agents;
using Azure.AI.Extensions.OpenAI;
using Azure.Identity;
using OpenAI.Responses;

#pragma warning disable OPENAI001

const string endpoint = "https://ai-foundry-project-bk-resource.services.ai.azure.com/api/projects/ai-foundry-project-bk";
const string agentName = "SearchAgent";
const string agentVersion = "5";

// Connect to your project using the endpoint from your project page
// The AzureCliCredential will use your logged-in Azure CLI identity, make sure to run `az login` first
AIProjectClient projectClient = new(endpoint: new Uri(endpoint), tokenProvider: new AzureCliCredential());

AgentReference agentReference = new(name: agentName, version: agentVersion);
ProjectResponsesClient responseClient = projectClient.GetProjectOpenAIClient().GetProjectResponsesClientForAgent(agentReference);
// Use the agent to generate a response
ResponseResult response = responseClient.CreateResponse(
    "Should I use async void?"
);

Console.WriteLine(response.GetOutputText());
