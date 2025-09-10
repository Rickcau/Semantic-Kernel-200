using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace DevOpsChatBot;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("🔧 DevOps ChatBot - Sample 02");
        Console.WriteLine("===============================\n");

        // Initialize configuration
        var configuration = LoadConfiguration();
        
        // Create and configure the Semantic Kernel with DevOps plugin
        var kernel = CreateKernelWithDevOpsPlugin(configuration);
        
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
    /// Create and configure the Semantic Kernel with Azure OpenAI and DevOps plugin
    /// </summary>
    static Kernel CreateKernelWithDevOpsPlugin(IConfiguration configuration)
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

        // Configure DevOps plugin
        var devOpsOrgUrl = configuration["AzureDevOps:OrganizationUrl"];
        var devOpsProject = configuration["AzureDevOps:ProjectName"];
        var devOpsToken = configuration["AzureDevOps:PersonalAccessToken"];

        if (string.IsNullOrEmpty(devOpsOrgUrl) || string.IsNullOrEmpty(devOpsProject) || string.IsNullOrEmpty(devOpsToken))
        {
            Console.WriteLine("⚠️ Warning: Azure DevOps configuration missing!");
            Console.WriteLine("DevOps functionality will be limited. Please configure:");
            Console.WriteLine("• AzureDevOps:OrganizationUrl");
            Console.WriteLine("• AzureDevOps:ProjectName");
            Console.WriteLine("• AzureDevOps:PersonalAccessToken\n");
        }
        else
        {
            // Add DevOps plugin to kernel
            var devOpsPlugin = new DevOpsPlugin(devOpsOrgUrl, devOpsProject, devOpsToken);
            kernel.Plugins.AddFromObject(devOpsPlugin, "DevOps");
            Console.WriteLine("✅ DevOps plugin loaded successfully\n");
        }

        return kernel;
    }

    /// <summary>
    /// Start the interactive chat loop with DevOps capabilities
    /// </summary>
    static async Task StartChatAsync(Kernel kernel)
    {
        Console.WriteLine("Welcome to the DevOps ChatBot!");
        Console.WriteLine("This AI assistant can help you with Azure DevOps queries using Semantic Kernel.");
        Console.WriteLine("\nTry asking questions like:");
        Console.WriteLine("• 'How many work items are assigned to John?'");
        Console.WriteLine("• 'Show me recent bugs assigned to Sarah'");
        Console.WriteLine("• 'What are the recent work items created?'");
        Console.WriteLine("• 'Get details for work item 1234'");
        Console.WriteLine("\nType 'exit' to quit.\n");

        var systemPrompt = """
            You are a helpful DevOps assistant powered by Microsoft Semantic Kernel with Azure DevOps integration.
            You can help users query Azure DevOps work items, bugs, and project information using the available functions.
            
            When users ask about work items, bugs, or DevOps-related queries, use the available DevOps functions to get real data.
            Be conversational and explain what you're doing. If you can't find specific information, suggest alternative queries.
            
            Available functions:
            - GetWorkItemCount: Count work items assigned to a person
            - GetBugCount: Count bugs assigned to a person  
            - GetRecentWorkItems: Get recent work items from the project
            - GetWorkItemDetails: Get detailed information about a specific work item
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
