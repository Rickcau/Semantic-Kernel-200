using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System.Text.Json;
using System.ComponentModel;
using ServiceNow.Prompts;
using System;
using System.Configuration;
using System.IO;
using _07_sk_servicenowdevops_prompt.Models; // Add this for Directory class

Console.WriteLine("Our Console App - Semantic Kernel Demo ServiceNowDevOps Prompt \n");

// Initialize configuration
var configuration = LoadConfiguration();

// Create and configure the Semantic Kernel
var kernel = CreateKernel(configuration);

// Specify response format using your model
// Here we specify that we want the response to be deserialized into the WorkItemSearchResult class
// This ensures that the response from the AI service is structured and can be easily used in your application
// using the WorkItemSearchResult type defined in WorkItemSearchResult.cs
var executionSettings = new OpenAIPromptExecutionSettings
{
    ResponseFormat = typeof(WorkItemSearchResult)
};


ChatHistory history = [];

var chatCompletionService = kernel.GetRequiredService<IChatCompletionService>();
var prompt = ServiceNowDevOpsPrompts.GetServiceNowDevOpsPrompt(@"{
    'result': [
        {
            'comments_and_work_notes': 'This is a comment with no work item',
            'sys_id': '1234567890abcdef',
            'number': 'INC0010001'
        },
        {
            'comments_and_work_notes': 'This is a comment with a DevOps work item BUG-12345',
            'sys_id': 'abcdef1234567890',
            'number': 'INC0010002'
        }
    ]
}");

try
{
    Console.WriteLine("Sending prompt to AI service... \n");
    var response = await kernel.InvokePromptAsync(prompt, new(executionSettings));
    Console.WriteLine("Response from ServiceNowDevOps Prompt:");
    Console.WriteLine(response.GetValue<string>());
    Console.WriteLine();

    Console.WriteLine("Deserialized Response:");
   // Deserialize to strongly typed object
   var searchResult = JsonSerializer.Deserialize<WorkItemSearchResult>(response.ToString());

    // Access the properties
    if(searchResult != null)
    {
            Console.WriteLine($"Item Found: {searchResult.ItemFound}");
            Console.WriteLine($"Work Item: {searchResult.WorkItem}");
            Console.WriteLine($"Comments: {searchResult.Comments}");
            Console.WriteLine($"Explanation: {searchResult.Explanation}");
        }
    else
        {
            Console.WriteLine("Failed to deserialize the response.");
            Console.WriteLine($"Raw response: {response}");
        }
    }
catch (Exception ex)
{
    Console.WriteLine($"❌ Error: {ex.GetType().Name} occurred while invoking the AI prompt");
    Console.WriteLine($"Message: {ex.Message}");
    
    // Display inner exception details if available
    if (ex.InnerException != null)
    {
        Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
    }
    
    // Display stack trace in debug environments
    #if DEBUG
    Console.WriteLine($"Stack Trace: {ex.StackTrace}");
    #endif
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