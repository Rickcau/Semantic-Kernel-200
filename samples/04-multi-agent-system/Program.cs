using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace MultiAgentChatBot;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("🤖 Multi-Agent ChatBot System - Sample 04");
        Console.WriteLine("===========================================\n");

        // Initialize configuration
        var configuration = LoadConfiguration();
        
        // Create specialized agent kernels and coordinator
        var (devOpsKernel, serviceNowKernel, coordinatorKernel) = CreateMultiAgentSystem(configuration);
        
        // Start the multi-agent chat loop
        await StartMultiAgentChatAsync(coordinatorKernel);
    }

    /// <summary>
    /// Load configuration from appsettings.json and user secrets
    /// </summary>
    static IConfiguration LoadConfiguration()
    {
        try
        {
            var currentDirectory = Directory.GetCurrentDirectory();
            Console.WriteLine($"Current directory: {currentDirectory}");

            var builder = new ConfigurationBuilder()
                .SetBasePath(currentDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true) // Changed to not optional
                .AddUserSecrets<Program>(optional: true)
                .AddEnvironmentVariables();

            var configuration = builder.Build();
            
            // Debug: Verify if we can read values from configuration
            var openAiEndpoint = configuration["AzureOpenAI:Endpoint"];
            var openAiApiKey = configuration["AzureOpenAI:ApiKey"];

            Console.WriteLine($"OpenAI Endpoint loaded: {!string.IsNullOrEmpty(openAiEndpoint)}");
            Console.WriteLine($"OpenAI API Key loaded: {!string.IsNullOrEmpty(openAiApiKey)}");

            return configuration;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error loading configuration: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
            }
            throw; // Re-throw to terminate application if configuration fails
        }
    }

    /// <summary>
    /// Create multiple specialized agent kernels and a coordinator
    /// </summary>
    static (Kernel devOpsKernel, Kernel serviceNowKernel, Kernel coordinatorKernel) CreateMultiAgentSystem(IConfiguration configuration)
    {
        // Validate Azure OpenAI configuration
        var deploymentName = configuration["AzureOpenAI:DeploymentName"] ?? "gpt-4";
        var endpoint = configuration["AzureOpenAI:Endpoint"];
        var apiKey = configuration["AzureOpenAI:ApiKey"];

        if (string.IsNullOrEmpty(endpoint) || string.IsNullOrEmpty(apiKey))
        {
            Console.WriteLine("❌ Azure OpenAI configuration missing!");
            Console.WriteLine("Please set AzureOpenAI:Endpoint and AzureOpenAI:ApiKey in appsettings.json or user secrets");
            Environment.Exit(1);
        }

        // Create DevOps Agent Kernel
        var devOpsKernel = CreateDevOpsAgentKernel(configuration, deploymentName, endpoint, apiKey);
        
        // Create ServiceNow Agent Kernel
        var serviceNowKernel = CreateServiceNowAgentKernel(configuration, deploymentName, endpoint, apiKey);
        
        // Create Coordinator Kernel
        var coordinatorKernel = CreateCoordinatorKernel(configuration, deploymentName, endpoint, apiKey, devOpsKernel, serviceNowKernel);

        return (devOpsKernel, serviceNowKernel, coordinatorKernel);
    }

    /// <summary>
    /// Create specialized DevOps agent kernel
    /// </summary>
    static Kernel CreateDevOpsAgentKernel(IConfiguration configuration, string deploymentName, string endpoint, string apiKey)
    {
        var kernelBuilder = Kernel.CreateBuilder();
        kernelBuilder.AddAzureOpenAIChatCompletion(deploymentName, endpoint, apiKey);
        kernelBuilder.Services.AddLogging(c => c.AddConsole().SetMinimumLevel(LogLevel.Warning));
        
        var kernel = kernelBuilder.Build();

        // Add DevOps plugin
        var devOpsOrgUrl = configuration["AzureDevOps:OrganizationUrl"];
        var devOpsProject = configuration["AzureDevOps:ProjectName"];
        var devOpsToken = configuration["AzureDevOps:PersonalAccessToken"];

        if (!string.IsNullOrEmpty(devOpsOrgUrl) && !string.IsNullOrEmpty(devOpsProject) && !string.IsNullOrEmpty(devOpsToken))
        {
            var devOpsPlugin = new DevOpsPlugin(devOpsOrgUrl, devOpsProject, devOpsToken);
            kernel.Plugins.AddFromObject(devOpsPlugin, "DevOps");
            Console.WriteLine("✅ DevOps Agent initialized");
        }
        else
        {
            Console.WriteLine("⚠️ DevOps Agent limited - missing configuration");
        }

        return kernel;
    }

    /// <summary>
    /// Create specialized ServiceNow agent kernel
    /// </summary>
    static Kernel CreateServiceNowAgentKernel(IConfiguration configuration, string deploymentName, string endpoint, string apiKey)
    {
        var kernelBuilder = Kernel.CreateBuilder();
        kernelBuilder.AddAzureOpenAIChatCompletion(deploymentName, endpoint, apiKey);
        kernelBuilder.Services.AddLogging(c => c.AddConsole().SetMinimumLevel(LogLevel.Warning));
        
        var kernel = kernelBuilder.Build();

        // Add ServiceNow plugin
        var serviceNowUrl = configuration["ServiceNow:InstanceUrl"];
        var serviceNowUser = configuration["ServiceNow:Username"];
        var serviceNowPass = configuration["ServiceNow:Password"];

        if (!string.IsNullOrEmpty(serviceNowUrl) && !string.IsNullOrEmpty(serviceNowUser) && !string.IsNullOrEmpty(serviceNowPass))
        {
            var serviceNowPlugin = new ServiceNowPlugin(serviceNowUrl, serviceNowUser, serviceNowPass);
            kernel.Plugins.AddFromObject(serviceNowPlugin, "ServiceNow");
            Console.WriteLine("✅ ServiceNow Agent initialized");
        }
        else
        {
            Console.WriteLine("⚠️ ServiceNow Agent limited - missing configuration");
        }

        return kernel;
    }

    /// <summary>
    /// Create coordinator kernel that orchestrates other agents
    /// </summary>
    static Kernel CreateCoordinatorKernel(IConfiguration configuration, string deploymentName, string endpoint, string apiKey, Kernel devOpsKernel, Kernel serviceNowKernel)
    {
        var kernelBuilder = Kernel.CreateBuilder();
        kernelBuilder.AddAzureOpenAIChatCompletion(deploymentName, endpoint, apiKey);
        kernelBuilder.Services.AddLogging(c => c.AddConsole().SetMinimumLevel(LogLevel.Warning));
        
        var kernel = kernelBuilder.Build();

        // Add the agent coordinator
        var coordinator = new AgentCoordinator(devOpsKernel, serviceNowKernel, kernel);
        kernel.Plugins.AddFromObject(coordinator, "Coordinator");
        
        Console.WriteLine("✅ Multi-Agent Coordinator initialized\n");
        
        return kernel;
    }

    /// <summary>
    /// Start the interactive multi-agent chat loop
    /// </summary>
    static async Task StartMultiAgentChatAsync(Kernel coordinatorKernel)
    {
        Console.WriteLine("Welcome to the Multi-Agent ChatBot System!");
        Console.WriteLine("This AI system coordinates multiple specialized agents for comprehensive IT support.");
        Console.WriteLine("\n🤖 Available Agents:");
        Console.WriteLine("• DevOps Agent - Azure DevOps work items, bugs, projects");
        Console.WriteLine("• ServiceNow Agent - Incidents, change requests, ITSM data");
        Console.WriteLine("• Health Analyzer - Cross-system health analysis");
        Console.WriteLine("• Correlation Agent - Cross-system pattern analysis");
        Console.WriteLine("\nTry asking questions like:");
        Console.WriteLine("• 'Analyze system health across all platforms'");
        Console.WriteLine("• 'Show me John's workload across DevOps and ServiceNow'");
        Console.WriteLine("• 'How many critical incidents and high-priority bugs do we have?'");
        Console.WriteLine("• 'Compare development activity with operational incidents'");
        Console.WriteLine("\nType 'exit' to quit.\n");

        var systemPrompt = """
            You are an intelligent multi-agent coordinator that manages specialized AI agents for IT operations.
            You have access to multiple agents and can route queries appropriately:
            
            1. DevOps Agent - For Azure DevOps queries (work items, bugs, projects)
            2. ServiceNow Agent - For ServiceNow/ITSM queries (incidents, change requests, tickets)
            3. Health Analyzer - For comprehensive system health analysis across both platforms
            4. Correlation Agent - For finding patterns and connections between systems
            
            When users ask questions:
            - Route single-system questions to the appropriate specialist agent
            - Use the Health Analyzer for overall system health queries
            - Use the Correlation Agent when looking for cross-system patterns or specific people's workloads
            - Provide context about which agents you're consulting
            - Synthesize information from multiple agents when needed
            
            Be conversational and explain your multi-agent approach to users.
            """;

        while (true)
        {
            Console.Write("You: ");
            var userInput = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(userInput) || userInput.ToLower() == "exit")
            {
                Console.WriteLine("👋 Multi-Agent System shutting down. Goodbye!");
                break;
            }

            try
            {
                Console.WriteLine("\n🧠 [Coordinator] Analyzing query and routing to appropriate agents...");
                
                // Create a complete prompt with system context and user input
                var fullPrompt = $"{systemPrompt}\n\nUser: {userInput}\nAssistant:";
                
                // Get response from the coordinator with agent orchestration
                var response = await coordinatorKernel.InvokePromptAsync(fullPrompt);
                
                Console.WriteLine($"\n🤖 Multi-Agent Response:\n{response.GetValue<string>()}");
                Console.WriteLine();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Multi-Agent System Error: {ex.Message}");
                Console.WriteLine("Please check your configuration and try again.\n");
            }
        }
    }
}
