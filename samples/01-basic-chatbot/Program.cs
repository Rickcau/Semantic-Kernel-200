using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace BasicChatBot;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("🤖 Basic ChatBot - Sample 01");
        Console.WriteLine("==============================\n");

        // Initialize configuration
        var configuration = LoadConfiguration();
        
        // Create and configure the Semantic Kernel
        var kernel = CreateKernel(configuration);
        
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
            endpoint: endpoint,
            apiKey: apiKey);

        // Add logging
        kernelBuilder.Services.AddLogging(c => c.AddConsole().SetMinimumLevel(LogLevel.Warning));

        return kernelBuilder.Build();
    }

    /// <summary>
    /// Start the interactive chat loop
    /// </summary>
    static async Task StartChatAsync(Kernel kernel)
    {
        Console.WriteLine("Welcome to the Basic ChatBot!");
        Console.WriteLine("This is a simple AI assistant powered by Semantic Kernel and Azure OpenAI.");
        Console.WriteLine("\nTry asking questions like:");
        Console.WriteLine("• 'What can you help me with?'");
        Console.WriteLine("• 'Tell me about AI'");
        Console.WriteLine("• 'How do chatbots work?'");
        Console.WriteLine("\nType 'exit' to quit.\n");

        var systemPrompt = """
            You are a helpful AI assistant. You're part of a demonstration of Microsoft Semantic Kernel.
            Be concise but friendly in your responses. If asked about your capabilities, explain that you're
            a basic chatbot that can answer general questions, and that future samples will add integration
            with Azure DevOps and ServiceNow for more specialized assistance.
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
                
                // Get response from the AI
                var response = await kernel.InvokePromptAsync(fullPrompt);
                
                Console.WriteLine(response.GetValue<string>());
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error: {ex.Message}");
                Console.WriteLine("Please check your Azure OpenAI configuration.\n");
            }
        }
    }
}
