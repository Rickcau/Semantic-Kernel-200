using Helper.AgentContainer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using System;
using System.Configuration;

Console.WriteLine("🤖 Basic ChatBot - Sample 01");
Console.WriteLine("==============================\n");

// Initialize configuration
var configuration = LoadConfiguration();

// Create and configure the Semantic Kernel
var kernel = CreateKernel(configuration);

// Create agent container with all necessary dependencies
var agentContainer = new AgentContainer(kernel, configuration);

// Start the chat loop
await StartChatAsync(kernel, agentContainer);

/// <summary>
/// Load configuration from appsettings.json and user secrets
/// </summary>
static IConfiguration LoadConfiguration()
{
    var builder = new ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory())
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
        serviceId: "azure-openai",
        endpoint: endpoint,
        apiKey: apiKey);

    // Add logging
    kernelBuilder.Services.AddLogging(c => c.AddConsole().SetMinimumLevel(LogLevel.Warning));

    return kernelBuilder.Build();
}

/// <summary>
/// Start the interactive chat loop
/// </summary>
static async Task StartChatAsync(Kernel kernel, AgentContainer agentContainer)
{
    Console.WriteLine("Welcome to the SK ChatCompletion Agents ChatBot!");
    Console.WriteLine("This is an example Multi-Agent AI assistant powered by Semantic Kernel ChatCompletion Agents and Azure OpenAI.");
    Console.WriteLine("\nTry asking questions like:");
    Console.WriteLine("• 'How many critical incidents and high-priority bugs do we have?'");
    Console.WriteLine("• 'What workitems are assigned to John Doe?'");
    Console.WriteLine("• 'Give me a list of the most recent workitems'");
    Console.WriteLine("\nType 'exit' to quit.\n");

    ChatHistory chatHistory = new ChatHistory();

    var systemPrompt = """
        You are a helpful AI assistant. You're part of a demonstration of Microsoft Semantic Kernel.
        Be concise but friendly in your responses. If asked about your capabilities, explain that you're
        a basic chatbot that can answer general questions, and that future samples will add integration
        with Azure DevOps and ServiceNow for more specialized assistance.

        """;
    // Process the chat request with existing history
    //var response = await agentContainer.ProcessChatRequestAsync(userInput, chatHistory);

    while (true)
    {
        Console.Write("You: ");
        var userInput = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(userInput) || userInput.ToLower() == "exit")
        {
            Console.WriteLine("👋 Goodbye!");
            break;
        }

        try
        {
            Console.Write("Bot: ");

            // Process the chat request with existing history
            var response = await agentContainer.ProcessChatRequestAsync(userInput, chatHistory);

            if (response.CoordinatorResponse != null)
            {
                Console.WriteLine($"\n[Coordinator Agent Response]: {response.CoordinatorResponse}\n");
            }
            if (response.DevOpsResponse != null)
            {
                Console.WriteLine($"\n[DevOps Agent Response]: {response.DevOpsResponse}\n");
            }
            if (response.ServiceNowResponse != null)
            {
                Console.WriteLine($"\n[ServiceNow Agent Response]: {response.ServiceNowResponse}\n");
            }
            Console.WriteLine();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error: {ex.Message}");
            Console.WriteLine("Please check your Azure OpenAI configuration.\n");
        }
    }
}

