// using Azure.AI.OpenAI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.OpenAI;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
// using OpenAI.Assistants;
//using OpenAI.Chat;
using OpenAI.Responses;
using System;
using System.ComponentModel;
using System.Configuration;
using System.IO;
using System.Text.Json;

Console.WriteLine("Our Console App - Semantic Kernel Demo Responses API \n");

// Initialize configuration
var configuration = LoadConfiguration();

// Create and configure the Semantic Kernel
// var kernel = CreateKernel(configuration);
var client = CreateAzureOpenAIResponsesClient(configuration);
OpenAIResponseAgent agent = new OpenAIResponseAgent(client)
{
    Name = "ResponseAgent",
    Instructions = "Answer all queries in English and French.",
};
// Invoke the agent and output the response
var responseItems = agent.InvokeAsync("What is the capital of France?");
await foreach (ChatMessageContent responseItem in responseItems)
{
    WriteAgentChatMessage(responseItem);
}


void WriteAgentChatMessage(ChatMessageContent message)
{
    // Include ChatMessageContent.AuthorName in output, if present.
    string authorExpression = message.Role == AuthorRole.User ? string.Empty : $" - {message.AuthorName ?? "*"}";
    // Include TextContent (via ChatMessageContent.Content), if present.
    string contentExpression = string.IsNullOrWhiteSpace(message.Content) ? string.Empty : message.Content;
    bool isCode = message.Metadata?.ContainsKey(OpenAIAssistantAgent.CodeInterpreterMetadataKey) ?? false;
    string codeMarker = isCode ? "\n  [CODE]\n" : " ";
    Console.WriteLine($"\n# {message.Role}{authorExpression}:{codeMarker}{contentExpression}");

    // Provide visibility for inner content (that isn't TextContent).
    foreach (KernelContent item in message.Items)
    {
        if (item is AnnotationContent annotation)
        {
            Console.WriteLine($"  [{item.GetType().Name}] {annotation.Label}: File #{annotation.ReferenceId}");
        }
        else if (item is FileReferenceContent fileReference)
        {
            Console.WriteLine($"  [{item.GetType().Name}] File #{fileReference.FileId}");
        }
        else if (item is ImageContent image)
        {
            Console.WriteLine($"  [{item.GetType().Name}] {image.Uri?.ToString() ?? image.DataUri ?? $"{image.Data?.Length} bytes"}");
        }
        else if (item is FunctionCallContent functionCall)
        {
            Console.WriteLine($"  [{item.GetType().Name}] {functionCall.Id}");
        }
        else if (item is FunctionResultContent functionResult)
        {
            // Use JsonSerializer to serialize the Result object to JSON
            string resultJson = functionResult.Result != null 
                ? JsonSerializer.Serialize(functionResult.Result) 
                : "*";
            Console.WriteLine($"  [{item.GetType().Name}] {functionResult.CallId} - {resultJson}");
        }
    }
}

// supporting functions
static IConfiguration LoadConfiguration()
{
    var builder = new ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory()) // This requires System.IO for Directory
        .AddJsonFile("appsettings.Local.json", optional: true)
        .AddUserSecrets<Program>(optional: true)
        .AddEnvironmentVariables();

    return builder.Build();
}

/// <summary>
/// Create and configure the Semantic Kernel with Azure OpenAI
/// </summary>
static OpenAIResponseClient CreateAzureOpenAIResponsesClient(IConfiguration configuration)
{
    // Configure Azure OpenAI service
    var deploymentName = configuration["AzureOpenAI:DeploymentName"] ?? throw new ArgumentNullException("AzureOpenAI:DeploymentName");
    var endpoint = configuration["AzureOpenAI:Endpoint"] ?? throw new ArgumentNullException("AzureOpenAI:Endpoint");
    var apiKey = configuration["AzureOpenAI:ApiKey"] ?? throw new ArgumentNullException("AzureOpenAI:ApiKey");

    Microsoft.SemanticKernel.Agents.;

    OpenAIResponseClient client = new("gpt-4o", apiKey);
    // OpenAIResponseAgent agent = new OpenAIResponseAgent(client);


    return client;
}


/// <summary>
/// Create and configure the Semantic Kernel with Azure OpenAI
/// </summary>
static Kernel CreateKernel(IConfiguration configuration)
{
    var kernelBuilder = Kernel.CreateBuilder();

    // Configure Azure OpenAI service
    var deploymentName = configuration["AzureOpenAI:DeploymentName"] ?? "gpt-4";
    var endpoint = configuration["AzureOpenAI:Endpoint"];
    var apiKey = configuration["AzureOpenAI:ApiKey"];

    if (string.IsNullOrEmpty(endpoint) || string.IsNullOrEmpty(apiKey))
    {
        Console.WriteLine("❌ Azure OpenAI configuration missing!");
        Console.WriteLine("Please set AzureOpenAI:Endpoint and AzureOpenAI:ApiKey in appsettings.json or user secrets");
        Environment.Exit(1);
    }

    kernelBuilder.AddAzureOpenAIChatCompletion(
           deploymentName: deploymentName,
           serviceId: "azure-open-ai",
           endpoint: endpoint,
           apiKey: apiKey);

    // Add logging
    kernelBuilder.Services.AddLogging(c => c.AddConsole().SetMinimumLevel(LogLevel.Warning));

    return kernelBuilder.Build();
}
