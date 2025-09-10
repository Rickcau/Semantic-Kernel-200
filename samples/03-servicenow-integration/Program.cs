using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace ServiceNowChatBot;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("🎫 ServiceNow ChatBot - Sample 03");
        Console.WriteLine("===================================\n");

        // Initialize configuration
        var configuration = LoadConfiguration();
        
        // Create and configure the Semantic Kernel with ServiceNow plugin
        var kernel = CreateKernelWithServiceNowPlugin(configuration);
        
        // Start the chat loop
        await StartChatAsync(kernel);
    }

    /// <summary>
    /// Load configuration from appsettings.json and user secrets
    /// </summary>
    static IConfiguration LoadConfiguration()
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddUserSecrets<Program>(optional: true)
            .AddEnvironmentVariables();

        return builder.Build();
    }

    /// <summary>
    /// Create and configure the Semantic Kernel with Azure OpenAI and ServiceNow plugin
    /// </summary>
    static Kernel CreateKernelWithServiceNowPlugin(IConfiguration configuration)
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
            endpoint: endpoint,
            apiKey: apiKey);

        // Add logging
        kernelBuilder.Services.AddLogging(c => c.AddConsole().SetMinimumLevel(LogLevel.Warning));

        var kernel = kernelBuilder.Build();

        // Configure ServiceNow plugin
        var serviceNowUrl = configuration["ServiceNow:InstanceUrl"];
        var serviceNowUser = configuration["ServiceNow:Username"];
        var serviceNowPass = configuration["ServiceNow:Password"];

        if (string.IsNullOrEmpty(serviceNowUrl) || string.IsNullOrEmpty(serviceNowUser) || string.IsNullOrEmpty(serviceNowPass))
        {
            Console.WriteLine("⚠️ Warning: ServiceNow configuration missing!");
            Console.WriteLine("ServiceNow functionality will be limited. Please configure:");
            Console.WriteLine("• ServiceNow:InstanceUrl");
            Console.WriteLine("• ServiceNow:Username");
            Console.WriteLine("• ServiceNow:Password\n");
        }
        else
        {
            // Add ServiceNow plugin to kernel
            var serviceNowPlugin = new ServiceNowPlugin(serviceNowUrl, serviceNowUser, serviceNowPass);
            kernel.Plugins.AddFromObject(serviceNowPlugin, "ServiceNow");
            Console.WriteLine("✅ ServiceNow plugin loaded successfully\n");
        }

        return kernel;
    }

    /// <summary>
    /// Start the interactive chat loop with ServiceNow capabilities
    /// </summary>
    static async Task StartChatAsync(Kernel kernel)
    {
        Console.WriteLine("Welcome to the ServiceNow ChatBot!");
        Console.WriteLine("This AI assistant can help you with ServiceNow queries using Semantic Kernel.");
        Console.WriteLine("\nTry asking questions like:");
        Console.WriteLine("• 'How many critical incidents are there?'");
        Console.WriteLine("• 'Show me incidents assigned to John Smith'");
        Console.WriteLine("• 'What are the recent incidents?'");
        Console.WriteLine("• 'Get details for incident INC0000123'");
        Console.WriteLine("• 'How many change requests are in New state?'");
        Console.WriteLine("\nType 'exit' to quit.\n");

        var systemPrompt = """
            You are a helpful ServiceNow assistant powered by Microsoft Semantic Kernel with ServiceNow integration.
            You can help users query ServiceNow incidents, change requests, and other ITSM data using the available functions.
            
            When users ask about incidents, tickets, change requests, or ServiceNow-related queries, use the available ServiceNow functions to get real data.
            Be conversational and explain what you're doing. If you can't find specific information, suggest alternative queries.
            
            Available functions:
            - GetIncidentCount: Count incidents by priority level
            - GetIncidentsAssignedTo: Get incidents assigned to a specific person
            - GetRecentIncidents: Get recent incidents from the instance
            - GetIncidentDetails: Get detailed information about a specific incident
            - GetChangeRequestCount: Count change requests by state
            """;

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
                
                // Create a complete prompt with system context and user input
                var fullPrompt = $"{systemPrompt}\n\nUser: {userInput}\nAssistant:";
                
                // Get response from the AI with function calling enabled
                var response = await kernel.InvokePromptAsync(fullPrompt);
                
                Console.WriteLine(response.GetValue<string>());
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error: {ex.Message}");
                Console.WriteLine("Please check your configuration and try again.\n");
            }
        }
    }
}
