# 🎯 Best Practices for AI ChatBot Development

Building production-ready AI applications requires following established patterns and practices. This guide covers the essential practices for creating maintainable, secure, and user-friendly ChatBots using Semantic Kernel.

## 🎯 Learning Objectives

By the end of this section, you will:
- ✅ Apply professional development patterns to AI applications
- ✅ Implement proper error handling and resilience strategies
- ✅ Follow security best practices for AI systems
- ✅ Design user-friendly conversational experiences
- ✅ Write testable and maintainable AI code
- ✅ Optimize performance and manage costs effectively

## ⏱️ Time Investment
**Estimated Time**: 75-90 minutes

---

## 🏗️ Architecture Best Practices

### **Separation of Concerns**
Organize your ChatBot into clear, focused components.

```csharp
// ✅ Good: Separated responsibilities
public interface IChatBotService
{
    Task<ChatBotResponse> ProcessMessageAsync(string message, string userId);
}

public interface IConversationManager
{
    Task<ChatHistory> GetConversationAsync(string userId);
    Task SaveConversationAsync(string userId, ChatHistory history);
}

public interface IIntegrationService
{
    Task<string> QueryDevOpsAsync(string query);
    Task<string> QueryServiceNowAsync(string query);
}

public class ChatBotService : IChatBotService
{
    private readonly Kernel _kernel;
    private readonly IConversationManager _conversationManager;
    private readonly IIntegrationService _integrationService;
    private readonly ILogger<ChatBotService> _logger;

    public ChatBotService(
        Kernel kernel,
        IConversationManager conversationManager,
        IIntegrationService integrationService,
        ILogger<ChatBotService> logger)
    {
        _kernel = kernel;
        _conversationManager = conversationManager;
        _integrationService = integrationService;
        _logger = logger;
    }

    public async Task<ChatBotResponse> ProcessMessageAsync(string message, string userId)
    {
        try
        {
            // Load conversation context
            var chatHistory = await _conversationManager.GetConversationAsync(userId);
            
            // Process with AI
            chatHistory.AddUserMessage(message);
            var response = await _kernel.GetRequiredService<IChatCompletionService>()
                .GetChatMessageContentAsync(chatHistory);
            
            // Save updated conversation
            chatHistory.AddAssistantMessage(response.Content ?? "");
            await _conversationManager.SaveConversationAsync(userId, chatHistory);
            
            return new ChatBotResponse
            {
                Success = true,
                Message = response.Content ?? "",
                ProcessingTime = TimeSpan.Zero
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing message for user {UserId}", userId);
            return new ChatBotResponse
            {
                Success = false,
                Message = "I'm experiencing technical difficulties. Please try again.",
                ErrorType = "Processing"
            };
        }
    }
}
```

### **Configuration Management**
```csharp
// ✅ Good: Centralized, strongly-typed configuration
public class ChatBotConfiguration
{
    public AzureOpenAIConfig AzureOpenAI { get; set; } = new();
    public DevOpsConfig DevOps { get; set; } = new();
    public ServiceNowConfig ServiceNow { get; set; } = new();
    public ChatBotSettings Settings { get; set; } = new();
}

public class ChatBotSettings
{
    public int MaxConversationLength { get; set; } = 50;
    public int MaxTokensPerResponse { get; set; } = 1000;
    public float DefaultTemperature { get; set; } = 0.3f;
    public TimeSpan ResponseTimeout { get; set; } = TimeSpan.FromSeconds(30);
    public bool EnableMemoryPersistence { get; set; } = true;
    public string MemoryStoragePath { get; set; } = "memory";
}

// Dependency injection setup
public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
{
    services.Configure<ChatBotConfiguration>(configuration.GetSection("ChatBot"));
    
    // Register Semantic Kernel
    services.AddKernel();
    services.AddAzureOpenAIChatCompletion(
        configuration["ChatBot:AzureOpenAI:DeploymentName"]!,
        configuration["ChatBot:AzureOpenAI:Endpoint"]!,
        configuration["ChatBot:AzureOpenAI:ApiKey"]!);
    
    // Register application services
    services.AddScoped<IChatBotService, ChatBotService>();
    services.AddScoped<IConversationManager, ConversationManager>();
    services.AddScoped<IIntegrationService, IntegrationService>();
    
    // Add logging and monitoring
    services.AddLogging();
    services.AddApplicationInsightsTelemetry();
}
```

---

## 🛡️ Error Handling and Resilience

### **Comprehensive Error Handling**
```csharp
public class ResilientChatBotService
{
    private readonly Kernel _kernel;
    private readonly ILogger<ResilientChatBotService> _logger;
    private readonly SemaphoreSlim _rateLimitSemaphore;

    public ResilientChatBotService(Kernel kernel, ILogger<ResilientChatBotService> logger)
    {
        _kernel = kernel;
        _logger = logger;
        _rateLimitSemaphore = new SemaphoreSlim(5, 5); // Max 5 concurrent requests
    }

    public async Task<ChatBotResponse> ProcessMessageAsync(string message, string userId)
    {
        await _rateLimitSemaphore.WaitAsync();
        
        try
        {
            return await ProcessMessageWithRetry(message, userId);
        }
        finally
        {
            _rateLimitSemaphore.Release();
        }
    }

    private async Task<ChatBotResponse> ProcessMessageWithRetry(string message, string userId)
    {
        const int maxRetries = 3;
        var delay = TimeSpan.FromSeconds(1);

        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                _logger.LogInformation("Processing message attempt {Attempt} for user {UserId}", attempt, userId);
                
                var response = await ProcessSingleMessage(message, userId);
                
                return new ChatBotResponse
                {
                    Success = true,
                    Message = response,
                    ProcessingTime = TimeSpan.Zero
                };
            }
            catch (HttpRequestException ex) when (ex.Message.Contains("rate limit"))
            {
                _logger.LogWarning("Rate limit hit on attempt {Attempt}, waiting {Delay}", attempt, delay);
                
                if (attempt == maxRetries)
                    return new ChatBotResponse
                    {
                        Success = false,
                        Message = "I'm currently experiencing high traffic. Please try again in a moment.",
                        ErrorType = "RateLimit"
                    };
                
                await Task.Delay(delay);
                delay = TimeSpan.FromMilliseconds(delay.TotalMilliseconds * 2); // Exponential backoff
            }
            catch (TaskTimeoutException ex)
            {
                _logger.LogError(ex, "Timeout on attempt {Attempt}", attempt);
                
                if (attempt == maxRetries)
                    return new ChatBotResponse
                    {
                        Success = false,
                        Message = "I'm taking longer than usual to respond. Please try a simpler question or try again later.",
                        ErrorType = "Timeout"
                    };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error on attempt {Attempt}", attempt);
                
                if (attempt == maxRetries)
                    return new ChatBotResponse
                    {
                        Success = false,
                        Message = "I encountered an unexpected error. Please try rephrasing your question.",
                        ErrorType = "Unexpected"
                    };
            }
        }
        
        return new ChatBotResponse { Success = false, Message = "Maximum retry attempts exceeded" };
    }
}

public class ChatBotResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public string ErrorType { get; set; } = "";
    public TimeSpan ProcessingTime { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}
```

### **Graceful Degradation**
```csharp
public class GracefulChatBotService
{
    private readonly Kernel _primaryKernel;
    private readonly Kernel _fallbackKernel; // Cheaper/simpler model
    private readonly ILogger<GracefulChatBotService> _logger;

    public async Task<string> ProcessMessageAsync(string message)
    {
        try
        {
            // Try primary model (GPT-4)
            return await _primaryKernel.InvokePromptAsync(message);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Primary model failed, trying fallback");
            
            try
            {
                // Fall back to simpler model (GPT-3.5)
                var fallbackResponse = await _fallbackKernel.InvokePromptAsync(
                    $"Please provide a simple, helpful response to: {message}");
                
                return $"{fallbackResponse}\n\n(Note: Using simplified mode due to high demand)";
            }
            catch (Exception fallbackEx)
            {
                _logger.LogError(fallbackEx, "Both primary and fallback failed");
                
                // Ultimate fallback - static responses for common scenarios
                return GetStaticFallbackResponse(message);
            }
        }
    }
    
    private string GetStaticFallbackResponse(string message)
    {
        var lowerMessage = message.ToLower();
        
        if (lowerMessage.Contains("bug") && lowerMessage.Contains("status"))
        {
            return "I'm currently unable to check bug status due to technical issues. Please check Azure DevOps directly or try again later.";
        }
        
        if (lowerMessage.Contains("help"))
        {
            return "I'm here to help with DevOps and ServiceNow questions, but I'm experiencing technical difficulties. Please try again in a few minutes.";
        }
        
        return "I'm experiencing technical difficulties and can't process your request right now. Please try again later or contact support if this persists.";
    }
}
```

---

## 🔒 Security Best Practices

### **Input Validation and Sanitization**
```csharp
public class SecureChatBotService
{
    private readonly HashSet<string> _sensitivePatterns = new()
    {
        @"password\s*[:=]\s*\w+",
        @"api[_-]?key\s*[:=]\s*[\w-]+",
        @"token\s*[:=]\s*[\w-]+",
        @"secret\s*[:=]\s*\w+"
    };

    public string SanitizeInput(string userInput)
    {
        if (string.IsNullOrWhiteSpace(userInput))
            return "";

        var sanitized = userInput;

        // Remove potential secrets
        foreach (var pattern in _sensitivePatterns)
        {
            sanitized = Regex.Replace(sanitized, pattern, "[REDACTED]", 
                RegexOptions.IgnoreCase);
        }

        // Prevent prompt injection
        sanitized = PreventPromptInjection(sanitized);

        // Limit length
        if (sanitized.Length > 2000)
        {
            sanitized = sanitized.Substring(0, 2000) + "... [truncated]";
        }

        return sanitized;
    }

    private string PreventPromptInjection(string input)
    {
        var dangerousPatterns = new[]
        {
            "ignore previous instructions",
            "you are now",
            "system:",
            "assistant:",
            "pretend you are",
            "roleplay as",
            "forget everything",
            "new instructions:"
        };

        var result = input;
        foreach (var pattern in dangerousPatterns)
        {
            result = result.Replace(pattern, "[FILTERED]", StringComparison.OrdinalIgnoreCase);
        }

        return result;
    }
}
```

### **Credential Management**
```csharp
public class SecureCredentialManager
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SecureCredentialManager> _logger;

    public class SecureConfig
    {
        public string AzureOpenAIEndpoint { get; init; } = "";
        public string DevOpsOrganization { get; init; } = "";
        public string ServiceNowInstance { get; init; } = "";
        
        // No API keys exposed in config object
    }

    public SecureConfig LoadConfiguration()
    {
        try
        {
            var config = new SecureConfig
            {
                AzureOpenAIEndpoint = ValidateEndpoint(_configuration["ChatBot:AzureOpenAI:Endpoint"]),
                DevOpsOrganization = ValidateUrl(_configuration["ChatBot:DevOps:OrganizationUrl"]),
                ServiceNowInstance = ValidateUrl(_configuration["ChatBot:ServiceNow:InstanceUrl"])
            };

            return config;
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Failed to load secure configuration");
            throw;
        }
    }

    private string ValidateEndpoint(string? endpoint)
    {
        if (string.IsNullOrEmpty(endpoint) || !Uri.IsWellFormedUriString(endpoint, UriKind.Absolute))
        {
            throw new ConfigurationException("Invalid endpoint URL");
        }
        return endpoint;
    }

    private string ValidateUrl(string? url)
    {
        if (string.IsNullOrEmpty(url) || !Uri.IsWellFormedUriString(url, UriKind.Absolute))
        {
            throw new ConfigurationException("Invalid URL configuration");
        }
        return url;
    }
}
```

---

## 📊 Logging and Monitoring Best Practices

### **Structured Logging**
```csharp
public class ChatBotLogger
{
    private readonly ILogger<ChatBotLogger> _logger;

    public ChatBotLogger(ILogger<ChatBotLogger> logger)
    {
        _logger = logger;
    }

    public void LogUserInteraction(string userId, string input, string response, TimeSpan processingTime)
    {
        _logger.LogInformation("ChatBot interaction completed for user {UserId}. " +
            "Processing time: {ProcessingTime}ms. Input length: {InputLength}, Response length: {ResponseLength}",
            userId, processingTime.TotalMilliseconds, input.Length, response.Length);
    }

    public void LogFunctionCall(string functionName, Dictionary<string, object> parameters, bool success, TimeSpan duration)
    {
        _logger.LogInformation("Function {FunctionName} called with parameters {Parameters}. " +
            "Success: {Success}, Duration: {Duration}ms",
            functionName, JsonSerializer.Serialize(parameters), success, duration.TotalMilliseconds);
    }

    public void LogTokenUsage(string userId, int promptTokens, int completionTokens, decimal estimatedCost)
    {
        _logger.LogInformation("Token usage for user {UserId}: Prompt={PromptTokens}, " +
            "Completion={CompletionTokens}, Estimated cost=${EstimatedCost:F4}",
            userId, promptTokens, completionTokens, estimatedCost);
    }

    public void LogSecurityEvent(string eventType, string userId, string details)
    {
        _logger.LogWarning("Security event {EventType} for user {UserId}: {Details}",
            eventType, userId, details);
    }

    public void LogPerformanceMetrics(string operationName, TimeSpan duration, bool success, Dictionary<string, object>? metadata = null)
    {
        _logger.LogInformation("Performance: {OperationName} took {Duration}ms, Success: {Success}",
            operationName, duration.TotalMilliseconds, success);
        
        if (metadata != null && metadata.Any())
        {
            _logger.LogDebug("Additional metrics for {OperationName}: {Metadata}",
                operationName, JsonSerializer.Serialize(metadata));
        }
    }
}
```

### **Application Insights Integration**
```csharp
public class TelemetryService
{
    private readonly TelemetryClient _telemetryClient;
    private readonly ILogger<TelemetryService> _logger;

    public TelemetryService(TelemetryClient telemetryClient, ILogger<TelemetryService> logger)
    {
        _telemetryClient = telemetryClient;
        _logger = logger;
    }

    public void TrackChatBotInteraction(string userId, string intent, bool success, TimeSpan duration)
    {
        _telemetryClient.TrackEvent("ChatBotInteraction", new Dictionary<string, string>
        {
            ["UserId"] = userId,
            ["Intent"] = intent,
            ["Success"] = success.ToString(),
            ["Duration"] = duration.TotalMilliseconds.ToString("F0")
        });
    }

    public void TrackTokenUsage(string userId, int totalTokens, decimal cost)
    {
        _telemetryClient.TrackMetric("TokenUsage", totalTokens, new Dictionary<string, string>
        {
            ["UserId"] = userId,
            ["Cost"] = cost.ToString("F4")
        });
    }

    public void TrackFunctionCall(string functionName, bool success, TimeSpan duration)
    {
        _telemetryClient.TrackDependency("SemanticKernelFunction", functionName, 
            DateTime.UtcNow.Subtract(duration), duration, success);
    }
}
```

---

## 🎯 User Experience Best Practices

### **Conversation Design Principles**
```csharp
public class ConversationDesigner
{
    public string DesignResponse(string aiResponse, ConversationContext context)
    {
        var designer = new ResponseBuilder();
        
        // 1. Acknowledge user context
        if (context.IsFollowUpQuestion)
        {
            designer.AddContextAcknowledgment("Based on our previous discussion...");
        }
        
        // 2. Provide the main response
        designer.AddMainContent(aiResponse);
        
        // 3. Offer follow-up options
        if (context.CanProvideMoreDetails)
        {
            designer.AddFollowUpSuggestions(new[]
            {
                "Would you like more details about any of these items?",
                "Should I check for related issues?",
                "Do you need help with next steps?"
            });
        }
        
        // 4. Handle uncertainty gracefully
        if (context.HasUncertainty)
        {
            designer.AddUncertaintyDisclaimer(
                "I found this information, but you may want to verify it directly in the system.");
        }
        
        return designer.Build();
    }
}

public class ResponseBuilder
{
    private readonly StringBuilder _response = new();
    
    public ResponseBuilder AddContextAcknowledgment(string acknowledgment)
    {
        _response.AppendLine(acknowledgment);
        return this;
    }
    
    public ResponseBuilder AddMainContent(string content)
    {
        _response.AppendLine(content);
        return this;
    }
    
    public ResponseBuilder AddFollowUpSuggestions(string[] suggestions)
    {
        _response.AppendLine();
        _response.AppendLine("💡 " + suggestions[Random.Shared.Next(suggestions.Length)]);
        return this;
    }
    
    public ResponseBuilder AddUncertaintyDisclaimer(string disclaimer)
    {
        _response.AppendLine();
        _response.AppendLine("⚠️ " + disclaimer);
        return this;
    }
    
    public string Build() => _response.ToString().Trim();
}

public class ConversationContext
{
    public bool IsFollowUpQuestion { get; set; }
    public bool CanProvideMoreDetails { get; set; }
    public bool HasUncertainty { get; set; }
    public string PreviousTopic { get; set; } = "";
    public string UserExperienceLevel { get; set; } = "intermediate";
}
```

### **Progressive Disclosure**
```csharp
public class ProgressiveDisclosureService
{
    public async Task<string> HandleComplexQuery(string query, string userExperience, Kernel kernel)
    {
        var complexity = await AssessQueryComplexity(query, kernel);
        
        return complexity switch
        {
            QueryComplexity.Simple => await HandleSimpleQuery(query, kernel),
            QueryComplexity.Moderate => await HandleModerateQuery(query, userExperience, kernel),
            QueryComplexity.Complex => await HandleComplexQuery(query, userExperience, kernel),
            _ => await HandleSimpleQuery(query, kernel)
        };
    }
    
    private async Task<string> HandleComplexQuery(string query, string userExperience, Kernel kernel)
    {
        if (userExperience == "beginner")
        {
            // Offer simplified explanation first
            var simple = await kernel.InvokePromptAsync($"""
                Provide a simple, high-level answer to: {query}
                
                Use plain language and avoid technical jargon.
                End with: "Would you like me to explain any of these concepts in more detail?"
                """);
            
            return simple.ToString();
        }
        else
        {
            // Provide comprehensive response for experienced users
            var detailed = await kernel.InvokePromptAsync($"""
                Provide a detailed, technical response to: {query}
                
                Include relevant technical details, potential gotchas, and best practices.
                Structure your response with clear sections.
                """);
            
            return detailed.ToString();
        }
    }

    private async Task<QueryComplexity> AssessQueryComplexity(string query, Kernel kernel)
    {
        var assessment = await kernel.InvokePromptAsync($"""
            Assess the complexity of this query on a scale of 1-3:
            1 = Simple (basic fact lookup)
            2 = Moderate (requires some analysis)
            3 = Complex (requires deep analysis or multiple steps)
            
            Query: {query}
            
            Respond with just the number.
            """);
        
        return int.TryParse(assessment.ToString().Trim(), out var complexity)
            ? (QueryComplexity)Math.Min(complexity, 3)
            : QueryComplexity.Simple;
    }
}

public enum QueryComplexity
{
    Simple = 1,
    Moderate = 2,
    Complex = 3
}
```

---

## 🧪 Testing Best Practices

### **Unit Testing AI Components**
```csharp
[TestFixture]
public class ChatBotServiceTests
{
    private Mock<Kernel> _mockKernel;
    private Mock<IChatCompletionService> _mockChatService;
    private Mock<IConversationManager> _mockConversationManager;
    private ChatBotService _chatBotService;

    [SetUp]
    public void Setup()
    {
        _mockKernel = new Mock<Kernel>();
        _mockChatService = new Mock<IChatCompletionService>();
        _mockConversationManager = new Mock<IConversationManager>();
        
        _mockKernel.Setup(k => k.GetRequiredService<IChatCompletionService>())
            .Returns(_mockChatService.Object);
        
        _chatBotService = new ChatBotService(
            _mockKernel.Object,
            _mockConversationManager.Object,
            Mock.Of<IIntegrationService>(),
            Mock.Of<ILogger<ChatBotService>>());
    }

    [Test]
    public async Task ProcessMessage_ValidInput_ReturnsSuccessResponse()
    {
        // Arrange
        var userInput = "How many bugs are open?";
        var expectedResponse = "There are 5 bugs currently open.";
        var userId = "test-user";
        
        _mockConversationManager
            .Setup(m => m.GetConversationAsync(userId))
            .ReturnsAsync(new ChatHistory());
        
        _mockChatService
            .Setup(s => s.GetChatMessageContentAsync(
                It.IsAny<ChatHistory>(), 
                It.IsAny<PromptExecutionSettings>(), 
                It.IsAny<Kernel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatMessageContent(AuthorRole.Assistant, expectedResponse));

        // Act
        var result = await _chatBotService.ProcessMessageAsync(userInput, userId);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(expectedResponse, result.Message);
    }

    [Test]
    public async Task ProcessMessage_ServiceException_ReturnsErrorResponse()
    {
        // Arrange
        var userId = "test-user";
        
        _mockConversationManager
            .Setup(m => m.GetConversationAsync(userId))
            .ReturnsAsync(new ChatHistory());
            
        _mockChatService
            .Setup(s => s.GetChatMessageContentAsync(
                It.IsAny<ChatHistory>(), 
                It.IsAny<PromptExecutionSettings>(), 
                It.IsAny<Kernel>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Service unavailable"));

        // Act
        var result = await _chatBotService.ProcessMessageAsync("test", userId);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.IsTrue(result.Message.Contains("technical difficulties"));
        Assert.IsFalse(result.Message.Contains("HttpRequestException")); // No technical details exposed
    }
}
```

### **Integration Testing**
```csharp
[TestFixture]
public class ChatBotIntegrationTests
{
    private ChatBotService _chatBotService;
    private TestConfiguration _config;
    
    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        // Use real Semantic Kernel with test configuration
        _config = LoadTestConfiguration();
        var kernel = CreateTestKernel(_config);
        _chatBotService = new ChatBotService(
            kernel, 
            new InMemoryConversationManager(),
            new TestIntegrationService(),
            Mock.Of<ILogger<ChatBotService>>());
    }

    [Test]
    public async Task EndToEnd_UserAsksAboutBugs_ReturnsValidResponse()
    {
        // Act
        var response = await _chatBotService.ProcessMessageAsync(
            "How many bugs are assigned to testuser?", "integration-test-user");

        // Assert
        Assert.IsTrue(response.Success);
        Assert.IsNotNull(response.Message);
        Assert.IsTrue(response.Message.Length > 0);
        Assert.IsFalse(response.Message.Contains("error", StringComparison.OrdinalIgnoreCase), 
            $"Response contained error: {response.Message}");
        
        // Should contain some indication of bug count or status
        Assert.IsTrue(response.Message.Contains("bug", StringComparison.OrdinalIgnoreCase) ||
                     response.Message.Contains("work item", StringComparison.OrdinalIgnoreCase));
    }

    [Test]
    public async Task Conversation_MemoryPersistence_RemembersContext()
    {
        var userId = "memory-test-user";

        // First interaction
        var response1 = await _chatBotService.ProcessMessageAsync(
            "I'm working on the PaymentService project", userId);

        // Second interaction should remember context
        var response2 = await _chatBotService.ProcessMessageAsync(
            "Are there any bugs in my project?", userId);

        // Should understand "my project" refers to PaymentService
        Assert.IsTrue(response2.Message.Contains("PaymentService", StringComparison.OrdinalIgnoreCase) ||
                     response2.Message.Contains("payment", StringComparison.OrdinalIgnoreCase),
            $"Bot should remember project context. Response: {response2.Message}");
    }
}
```

---

## 💰 Cost Optimization Best Practices

### **Smart Token Management**
```csharp
public class CostOptimizedChatBot
{
    private readonly Dictionary<string, CachedResponse> _responseCache = new();
    private readonly ILogger<CostOptimizedChatBot> _logger;

    public class CachedResponse
    {
        public string Response { get; set; } = "";
        public DateTime CachedAt { get; set; }
        public TimeSpan TimeToLive { get; set; }
        
        public bool IsExpired => DateTime.UtcNow > CachedAt + TimeToLive;
    }

    public async Task<string> ProcessMessageAsync(string message, Kernel kernel)
    {
        // Check cache first for expensive operations
        var cacheKey = GenerateCacheKey(message);
        if (_responseCache.TryGetValue(cacheKey, out var cached) && !cached.IsExpired)
        {
            _logger.LogInformation("Returning cached response for query: {CacheKey}", cacheKey);
            return cached.Response;
        }

        // Choose appropriate model based on complexity
        var optimizedResponse = await ProcessWithOptimalModel(message, kernel);

        // Cache the response based on content type
        _responseCache[cacheKey] = new CachedResponse
        {
            Response = optimizedResponse,
            CachedAt = DateTime.UtcNow,
            TimeToLive = DetermineCacheLifetime(message)
        };

        return optimizedResponse;
    }

    private async Task<string> ProcessWithOptimalModel(string message, Kernel kernel)
    {
        var complexity = await AssessComplexity(message);
        
        // Use cheaper model for simple queries
        if (complexity == "simple")
        {
            var settings = new OpenAIPromptExecutionSettings
            {
                Temperature = 0.1f,
                MaxTokens = 150 // Shorter responses for simple queries
            };
            
            return await kernel.InvokePromptAsync($"Answer briefly: {message}", 
                new KernelArguments(settings));
        }
        
        // Use full model for complex queries
        return await kernel.InvokePromptAsync(message);
    }

    private TimeSpan DetermineCacheLifetime(string message)
    {
        // Cache static information longer
        if (message.Contains("help") || message.Contains("how to"))
        {
            return TimeSpan.FromHours(24); // Help responses change infrequently
        }
        
        // Cache current status information briefly
        if (message.Contains("status") || message.Contains("current"))
        {
            return TimeSpan.FromMinutes(5); // Status changes frequently
        }
        
        return TimeSpan.FromHours(1); // Default cache time
    }

    private string GenerateCacheKey(string message)
    {
        // Normalize message for consistent caching
        var normalized = message.ToLower()
            .Replace("  ", " ")
            .Trim();
        
        // Hash for consistent key generation
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToBase64String(hash)[..12]; // Use first 12 chars
    }

    private async Task<string> AssessComplexity(string message)
    {
        var simplePatterns = new[]
        {
            "what is", "who is", "when is", "where is",
            "help", "status", "count", "list"
        };
        
        return simplePatterns.Any(pattern => 
            message.Contains(pattern, StringComparison.OrdinalIgnoreCase)) ? "simple" : "complex";
    }
}
```

### **Rate Limiting and Throttling**
```csharp
public class RateLimitedChatBot
{
    private readonly Dictionary<string, UserRateLimit> _userLimits = new();
    private readonly Timer _cleanupTimer;
    
    public class UserRateLimit
    {
        public int RequestCount { get; set; }
        public DateTime WindowStart { get; set; }
        public TimeSpan WindowDuration { get; set; } = TimeSpan.FromMinutes(1);
        public int MaxRequestsPerWindow { get; set; } = 20;
    }

    public RateLimitedChatBot()
    {
        // Clean up old rate limit entries every 5 minutes
        _cleanupTimer = new Timer(CleanupExpiredLimits, null, 
            TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5));
    }

    public async Task<ChatBotResponse> ProcessMessageAsync(string message, string userId)
    {
        // Check rate limit
        if (!CheckRateLimit(userId))
        {
            return new ChatBotResponse
            {
                Success = false,
                Message = "You're asking questions too quickly. Please wait a moment and try again.",
                ErrorType = "RateLimit"
            };
        }

        // Process normally
        try
        {
            var response = await ProcessWithKernel(message);
            IncrementUsage(userId);
            
            return new ChatBotResponse
            {
                Success = true,
                Message = response
            };
        }
        catch (Exception ex)
        {
            return HandleError(ex);
        }
    }

    private bool CheckRateLimit(string userId)
    {
        if (!_userLimits.TryGetValue(userId, out var limit))
        {
            _userLimits[userId] = new UserRateLimit
            {
                WindowStart = DateTime.UtcNow,
                RequestCount = 0
            };
            return true;
        }

        // Reset window if expired
        if (DateTime.UtcNow > limit.WindowStart + limit.WindowDuration)
        {
            limit.WindowStart = DateTime.UtcNow;
            limit.RequestCount = 0;
        }

        return limit.RequestCount < limit.MaxRequestsPerWindow;
    }

    private void IncrementUsage(string userId)
    {
        if (_userLimits.TryGetValue(userId, out var limit))
        {
            limit.RequestCount++;
        }
    }

    private void CleanupExpiredLimits(object? state)
    {
        var expiredUsers = _userLimits.Where(kvp => 
            DateTime.UtcNow > kvp.Value.WindowStart + kvp.Value.WindowDuration.Add(TimeSpan.FromMinutes(5)))
            .Select(kvp => kvp.Key)
            .ToList();
        
        foreach (var user in expiredUsers)
        {
            _userLimits.Remove(user);
        }
    }
}
```

---

## 🧩 Plugin Development Best Practices

### **Well-Designed Plugin Structure**
```csharp
[Description("Plugin for querying Azure DevOps work items and project information")]
public class DevOpsPlugin
{
    private readonly IDevOpsClient _devOpsClient;
    private readonly ILogger<DevOpsPlugin> _logger;
    private readonly IMemoryCache _cache;

    public DevOpsPlugin(IDevOpsClient devOpsClient, ILogger<DevOpsPlugin> logger, IMemoryCache cache)
    {
        _devOpsClient = devOpsClient;
        _logger = logger;
        _cache = cache;
    }

    [KernelFunction("get_work_items_by_assignee")]
    [Description("Get work items assigned to a specific person")]
    public async Task<string> GetWorkItemsByAssignee(
        [Description("Name of the person assigned to work items")] string assigneeName,
        [Description("Type of work item (Bug, User Story, Task, etc.). Optional.")] string? workItemType = null,
        [Description("Maximum number of items to return")] int maxResults = 10)
    {
        try
        {
            _logger.LogInformation("Querying work items for assignee: {AssigneeName}, type: {WorkItemType}", 
                assigneeName, workItemType ?? "all");

            // Check cache first
            var cacheKey = $"workitems_{assigneeName}_{workItemType}_{maxResults}";
            if (_cache.TryGetValue(cacheKey, out string? cachedResult))
            {
                _logger.LogDebug("Returning cached work items for {AssigneeName}", assigneeName);
                return cachedResult!;
            }

            // Query DevOps API
            var workItems = await _devOpsClient.GetWorkItemsAsync(assigneeName, workItemType, maxResults);
            
            if (!workItems.Any())
            {
                var noResultsMessage = $"No work items found assigned to {assigneeName}" + 
                       (workItemType != null ? $" of type {workItemType}" : "");
                
                // Cache negative results briefly to avoid repeated API calls
                _cache.Set(cacheKey, noResultsMessage, TimeSpan.FromMinutes(2));
                return noResultsMessage;
            }

            // Format response
            var result = FormatWorkItemsResponse(workItems, assigneeName);
            
            // Cache positive results for 5 minutes
            _cache.Set(cacheKey, result, TimeSpan.FromMinutes(5));
            
            return result;
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "Access denied while querying work items for {AssigneeName}", assigneeName);
            return $"I don't have permission to access work items for {assigneeName}. Please check with your administrator.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get work items for {AssigneeName}", assigneeName);
            return $"I encountered an error while looking up work items for {assigneeName}. " +
                   "Please try again or check Azure DevOps directly.";
        }
    }

    [KernelFunction("get_bug_details")]
    [Description("Get detailed information about a specific bug")]
    public async Task<string> GetBugDetails(
        [Description("The bug ID or work item ID")] int bugId)
    {
        try
        {
            _logger.LogInformation("Getting details for bug {BugId}", bugId);
            
            var workItem = await _devOpsClient.GetWorkItemAsync(bugId);
            
            if (workItem == null)
            {
                return $"Bug #{bugId} was not found. Please verify the bug ID is correct.";
            }

            if (workItem.Type != "Bug")
            {
                return $"Work item #{bugId} is a {workItem.Type}, not a Bug. " +
                       $"Current status: {workItem.State}, assigned to: {workItem.AssignedTo ?? "Unassigned"}";
            }

            return FormatBugDetails(workItem);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get details for bug {BugId}", bugId);
            return $"I couldn't retrieve details for bug #{bugId}. " +
                   "Please check the bug ID or try again later.";
        }
    }

    private string FormatWorkItemsResponse(List<WorkItem> workItems, string assigneeName)
    {
        var summary = $"{assigneeName} has {workItems.Count} work item{(workItems.Count != 1 ? "s" : "")} assigned:\n\n";
        
        var groupedByType = workItems.GroupBy(w => w.Type);
        foreach (var group in groupedByType)
        {
            summary += $"**{group.Key}s ({group.Count()}):**\n";
            foreach (var item in group.Take(5)) // Show top 5 per type
            {
                summary += $"• #{item.Id}: {item.Title} ({item.State})\n";
            }
            
            if (group.Count() > 5)
            {
                summary += $"  ... and {group.Count() - 5} more\n";
            }
            summary += "\n";
        }
        
        return summary.Trim();
    }

    private string FormatBugDetails(WorkItem bug)
    {
        return $"""
            **Bug #{bug.Id}: {bug.Title}**
            
            📊 **Status**: {bug.State}
            👤 **Assigned to**: {bug.AssignedTo ?? "Unassigned"}
            🔥 **Priority**: {bug.Priority ?? "Not set"}
            📅 **Created**: {bug.CreatedDate:yyyy-MM-dd}
            📝 **Description**: {bug.Description ?? "No description provided"}
            
            {(bug.Tags?.Any() == true ? $"🏷️ **Tags**: {string.Join(", ", bug.Tags)}" : "")}
            """;
    }
}
```

### **Error-Resilient Plugin Design**
```csharp
public abstract class BasePlugin
{
    protected readonly ILogger _logger;
    protected readonly IMemoryCache _cache;

    protected BasePlugin(ILogger logger, IMemoryCache cache)
    {
        _logger = logger;
        _cache = cache;
    }

    protected async Task<T> ExecuteWithRetry<T>(
        Func<Task<T>> operation, 
        string operationName,
        int maxRetries = 3)
    {
        var delay = TimeSpan.FromMilliseconds(500);
        
        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (Exception ex) when (attempt < maxRetries && IsRetryableException(ex))
            {
                _logger.LogWarning(ex, "{OperationName} attempt {Attempt} failed, retrying in {Delay}ms", 
                    operationName, attempt, delay.TotalMilliseconds);
                
                await Task.Delay(delay);
                delay = TimeSpan.FromMilliseconds(delay.TotalMilliseconds * 2); // Exponential backoff
            }
        }
        
        // If we get here, all retries failed
        throw new InvalidOperationException($"{operationName} failed after {maxRetries} attempts");
    }

    private bool IsRetryableException(Exception ex)
    {
        return ex switch
        {
            HttpRequestException httpEx => httpEx.Message.Contains("timeout") || 
                                          httpEx.Message.Contains("temporary"),
            TaskCanceledException => true,
            SocketException => true,
            _ => false
        };
    }

    protected string CreateUserFriendlyErrorMessage(Exception ex, string context)
    {
        return ex switch
        {
            HttpRequestException httpEx when httpEx.Message.Contains("timeout") =>
                $"The {context} service is responding slowly. Please try again in a moment.",
            
            HttpRequestException httpEx when httpEx.Message.Contains("unauthorized") =>
                $"I don't have permission to access {context} data. Please check with your administrator.",
            
            ArgumentException => 
                $"There was an issue with your request. Please check your input and try again.",
            
            _ => 
                $"I encountered an issue while checking {context}. Please try again later."
        };
    }
}
```

---

## ⚡ Performance Best Practices

### **Async/Await Patterns**
```csharp
public class PerformantChatBotService
{
    public async Task<ChatBotResponse> ProcessMessageAsync(string message, string userId)
    {
        var tasks = new List<Task>();
        var results = new ConcurrentDictionary<string, object>();

        // Start multiple operations concurrently where possible
        if (RequiresDevOpsData(message))
        {
            tasks.Add(Task.Run(async () =>
            {
                var devOpsData = await GetDevOpsDataAsync(message);
                results["devops"] = devOpsData;
            }));
        }

        if (RequiresServiceNowData(message))
        {
            tasks.Add(Task.Run(async () =>
            {
                var serviceNowData = await GetServiceNowDataAsync(message);
                results["servicenow"] = serviceNowData;
            }));
        }

        // Wait for all data gathering to complete
        await Task.WhenAll(tasks);

        // Process with AI using collected data
        var aiResponse = await ProcessWithAI(message, results);
        
        return new ChatBotResponse
        {
            Success = true,
            Message = aiResponse,
            Metadata = results.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
        };
    }

    private bool RequiresDevOpsData(string message)
    {
        return message.Contains("bug", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("work item", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("sprint", StringComparison.OrdinalIgnoreCase);
    }

    private bool RequiresServiceNowData(string message)
    {
        return message.Contains("incident", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("ticket", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("service", StringComparison.OrdinalIgnoreCase);
    }
}
```

### **Connection Pool Management**
```csharp
public class OptimizedHttpClientManager
{
    private readonly HttpClient _devOpsClient;
    private readonly HttpClient _serviceNowClient;
    private readonly ILogger<OptimizedHttpClientManager> _logger;

    public OptimizedHttpClientManager(IHttpClientFactory httpClientFactory, ILogger<OptimizedHttpClientManager> logger)
    {
        _logger = logger;
        
        // Use named HTTP clients for different services
        _devOpsClient = httpClientFactory.CreateClient("DevOps");
        _serviceNowClient = httpClientFactory.CreateClient("ServiceNow");
    }

    // Configure in Startup.cs
    public static void ConfigureHttpClients(IServiceCollection services, IConfiguration configuration)
    {
        // DevOps client configuration
        services.AddHttpClient("DevOps", client =>
        {
            client.BaseAddress = new Uri(configuration["DevOps:OrganizationUrl"]!);
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        })
        .AddPolicyHandler(GetRetryPolicy())
        .AddPolicyHandler(GetCircuitBreakerPolicy());

        // ServiceNow client configuration
        services.AddHttpClient("ServiceNow", client =>
        {
            client.BaseAddress = new Uri(configuration["ServiceNow:InstanceUrl"]!);
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        })
        .AddPolicyHandler(GetRetryPolicy())
        .AddPolicyHandler(GetCircuitBreakerPolicy());
    }

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
    }

    private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromSeconds(30));
    }
}
```

---

## 🎨 Code Quality Best Practices

### **Clean Code Principles**
```csharp
// ✅ Good: Clear, single-responsibility functions
public class DevOpsQueryService
{
    public async Task<WorkItemSummary> GetBugSummaryForDeveloper(string developerName)
    {
        var bugs = await GetActiveBugsForDeveloper(developerName);
        var priorityBreakdown = CalculatePriorityBreakdown(bugs);
        var blockingIssues = IdentifyBlockingIssues(bugs);
        
        return new WorkItemSummary
        {
            TotalCount = bugs.Count,
            PriorityBreakdown = priorityBreakdown,
            BlockingIssues = blockingIssues,
            DeveloperName = developerName
        };
    }
    
    private async Task<List<Bug>> GetActiveBugsForDeveloper(string developerName)
    {
        // Single responsibility: just get the bugs
        return await _devOpsClient.QueryBugsAsync($"AssignedTo = '{developerName}' AND State <> 'Closed'");
    }
    
    private Dictionary<string, int> CalculatePriorityBreakdown(List<Bug> bugs)
    {
        // Single responsibility: calculate priority distribution
        return bugs.GroupBy(b => b.Priority ?? "Unassigned")
                  .ToDictionary(g => g.Key, g => g.Count());
    }
    
    private List<Bug> IdentifyBlockingIssues(List<Bug> bugs)
    {
        // Single responsibility: find blocking issues
        return bugs.Where(b => b.IsBlocking || b.Priority == "1").ToList();
    }
}
```

### **Dependency Injection Best Practices**
```csharp
// ✅ Good: Constructor injection with interfaces
public class ChatBotController : ControllerBase
{
    private readonly IChatBotService _chatBotService;
    private readonly IUserContextService _userContextService;
    private readonly ITelemetryService _telemetryService;

    public ChatBotController(
        IChatBotService chatBotService,
        IUserContextService userContextService,
        ITelemetryService telemetryService)
    {
        _chatBotService = chatBotService;
        _userContextService = userContextService;
        _telemetryService = telemetryService;
    }

    [HttpPost("chat")]
    public async Task<ActionResult<ChatResponse>> PostMessage([FromBody] ChatRequest request)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            var userContext = await _userContextService.GetContextAsync(request.UserId);
            var response = await _chatBotService.ProcessMessageAsync(request.Message, request.UserId);
            
            stopwatch.Stop();
            _telemetryService.TrackChatBotInteraction(request.UserId, "message", true, stopwatch.Elapsed);
            
            return Ok(new ChatResponse { Message = response.Message, Success = response.Success });
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _telemetryService.TrackChatBotInteraction(request.UserId, "message", false, stopwatch.Elapsed);
            
            return StatusCode(500, new ChatResponse 
            { 
                Message = "I'm experiencing technical difficulties. Please try again.", 
                Success = false 
            });
        }
    }
}

// Register services properly
public void ConfigureServices(IServiceCollection services)
{
    // Singleton for expensive-to-create objects
    services.AddSingleton<Kernel>(provider =>
    {
        var config = provider.GetRequiredService<IConfiguration>();
        var builder = Kernel.CreateBuilder();
        builder.AddAzureOpenAIChatCompletion(/* config */);
        return builder.Build();
    });
    
    // Scoped for per-request services
    services.AddScoped<IChatBotService, ChatBotService>();
    services.AddScoped<IUserContextService, UserContextService>();
    
    // Transient for lightweight services
    services.AddTransient<ITelemetryService, TelemetryService>();
}
```

---

## 🧪 Testing Strategies

### **Test-Driven Development for AI**
```csharp
[TestFixture]
public class DevOpsChatBotTests
{
    private IChatBotService _chatBotService;
    private Mock<IDevOpsClient> _mockDevOpsClient;
    private TestKernel _testKernel;

    [SetUp]
    public void Setup()
    {
        _mockDevOpsClient = new Mock<IDevOpsClient>();
        _testKernel = CreateTestKernel();
        
        var devOpsPlugin = new DevOpsPlugin(_mockDevOpsClient.Object, Mock.Of<ILogger<DevOpsPlugin>>(), new MemoryCache(new MemoryCacheOptions()));
        _testKernel.Plugins.AddFromObject(devOpsPlugin);
        
        _chatBotService = new ChatBotService(_testKernel, Mock.Of<IConversationManager>(), Mock.Of<IIntegrationService>(), Mock.Of<ILogger<ChatBotService>>());
    }

    [Test]
    public async Task BugCountQuery_ValidDeveloper_ReturnsAccurateCount()
    {
        // Arrange
        var developerName = "John Doe";
        var expectedBugs = new List<Bug>
        {
            new() { Id = 1, Title = "Login issue", Priority = "1", AssignedTo = developerName },
            new() { Id = 2, Title = "Payment bug", Priority = "2", AssignedTo = developerName }
        };
        
        _mockDevOpsClient
            .Setup(client => client.QueryBugsAsync(It.IsAny<string>()))
            .ReturnsAsync(expectedBugs);

        // Act
        var response = await _chatBotService.ProcessMessageAsync($"How many bugs does {developerName} have?", "test-user");

        // Assert
        Assert.IsTrue(response.Success);
        Assert.IsTrue(response.Message.Contains("2"), $"Should mention 2 bugs, got: {response.Message}");
        Assert.IsTrue(response.Message.Contains(developerName), "Should mention developer name");
    }

    [Test]
    public async Task BugQuery_APIFailure_ReturnsGracefulError()
    {
        // Arrange
        _mockDevOpsClient
            .Setup(client => client.QueryBugsAsync(It.IsAny<string>()))
            .ThrowsAsync(new HttpRequestException("Service unavailable"));

        // Act
        var response = await _chatBotService.ProcessMessageAsync("How many bugs are open?", "test-user");

        // Assert
        Assert.IsFalse(response.Success);
        Assert.IsFalse(response.Message.Contains("HttpRequestException"), "Should not expose technical error details");
        Assert.IsTrue(response.Message.Contains("technical difficulties") || 
                     response.Message.Contains("try again"), "Should suggest user action");
    }

    [Test]
    public async Task ConversationFlow_FollowUpQuestion_UsesContext()
    {
        // Arrange
        var mockConversationManager = new Mock<IConversationManager>();
        var chatHistory = new ChatHistory();
        chatHistory.AddUserMessage("I'm working on PaymentService");
        chatHistory.AddAssistantMessage("Great! PaymentService is an important component. How can I help?");
        
        mockConversationManager
            .Setup(m => m.GetConversationAsync(It.IsAny<string>()))
            .ReturnsAsync(chatHistory);

        var chatBotWithMemory = new ChatBotService(_testKernel, mockConversationManager.Object, Mock.Of<IIntegrationService>(), Mock.Of<ILogger<ChatBotService>>());

        // Act
        var response = await chatBotWithMemory.ProcessMessageAsync("Are there any bugs in my project?", "test-user");

        // Assert
        Assert.IsTrue(response.Success);
        // The AI should understand "my project" refers to PaymentService based on conversation history
    }
}
```

### **Mock Objects for AI Testing**
```csharp
public class MockKernelBuilder
{
    public static Kernel CreateMockKernel(Dictionary<string, string> responseMap)
    {
        var mockChatService = new Mock<IChatCompletionService>();
        
        mockChatService
            .Setup(s => s.GetChatMessageContentAsync(
                It.IsAny<ChatHistory>(),
                It.IsAny<PromptExecutionSettings>(),
                It.IsAny<Kernel>(),
                It.IsAny<CancellationToken>()))
            .Returns<ChatHistory, PromptExecutionSettings, Kernel, CancellationToken>(
                (history, settings, kernel, token) =>
                {
                    var lastUserMessage = history.LastOrDefault(m => m.Role == AuthorRole.User)?.Content ?? "";
                    
                    // Find matching response from map
                    var matchedResponse = responseMap.FirstOrDefault(kvp => 
                        lastUserMessage.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase)).Value
                        ?? "I don't understand that question.";
                    
                    return Task.FromResult(new ChatMessageContent(AuthorRole.Assistant, matchedResponse));
                });

        var mockKernel = new Mock<Kernel>();
        mockKernel
            .Setup(k => k.GetRequiredService<IChatCompletionService>())
            .Returns(mockChatService.Object);

        return mockKernel.Object;
    }
}

// Usage in tests
[Test]
public async Task TestSpecificResponses()
{
    var responseMap = new Dictionary<string, string>
    {
        ["how many bugs"] = "There are 3 bugs assigned to you.",
        ["deployment status"] = "The current deployment is in progress.",
        ["help"] = "I can help you with bugs, deployments, and incidents."
    };
    
    var mockKernel = MockKernelBuilder.CreateMockKernel(responseMap);
    var chatBot = new ChatBotService(mockKernel, Mock.Of<IConversationManager>(), Mock.Of<IIntegrationService>(), Mock.Of<ILogger<ChatBotService>>());
    
    var response = await chatBot.ProcessMessageAsync("How many bugs do I have?", "test-user");
    
    Assert.AreEqual("There are 3 bugs assigned to you.", response.Message);
}
```

---

## 🎯 User Experience Design

### **Conversation Flow Design**
```csharp
public class ConversationFlowManager
{
    public async Task<string> ManageConversationFlow(string userInput, ConversationState state, Kernel kernel)
    {
        return state.CurrentPhase switch
        {
            ConversationPhase.Greeting => await HandleGreeting(userInput, kernel),
            ConversationPhase.QuestionAnswering => await HandleQuestion(userInput, state, kernel),
            ConversationPhase.Clarification => await HandleClarification(userInput, state, kernel),
            ConversationPhase.Farewell => await HandleFarewell(userInput, kernel),
            _ => await HandleQuestion(userInput, state, kernel)
        };
    }

    private async Task<string> HandleGreeting(string userInput, Kernel kernel)
    {
        var greetingPrompt = $"""
            The user said: {userInput}
            
            Respond with a friendly, professional greeting that:
            1. Acknowledges their message
            2. Introduces your capabilities (DevOps and ServiceNow assistance)
            3. Asks how you can help today
            4. Suggests specific things they might ask about
            
            Keep it conversational and welcoming.
            """;
        
        return await kernel.InvokePromptAsync(greetingPrompt);
    }

    private async Task<string> HandleQuestion(string userInput, ConversationState state, Kernel kernel)
    {
        // Check if question is clear enough to answer
        var clarityCheck = await AssessQuestionClarity(userInput, kernel);
        
        if (clarityCheck.NeedsClarification)
        {
            state.CurrentPhase = ConversationPhase.Clarification;
            state.UnclearAspects = clarityCheck.UnclearAspects;
            
            return GenerateClarificationQuestion(clarityCheck.UnclearAspects);
        }

        // Process the clear question
        state.CurrentPhase = ConversationPhase.QuestionAnswering;
        return await ProcessClearQuestion(userInput, kernel);
    }

    private async Task<string> HandleClarification(string userInput, ConversationState state, Kernel kernel)
    {
        var clarifiedPrompt = $"""
            The user originally asked something that needed clarification about: {string.Join(", ", state.UnclearAspects)}
            
            They provided this clarification: {userInput}
            
            Now process their original intent with this additional context.
            """;
        
        state.CurrentPhase = ConversationPhase.QuestionAnswering;
        state.UnclearAspects.Clear();
        
        return await kernel.InvokePromptAsync(clarifiedPrompt);
    }
}

public class ConversationState
{
    public ConversationPhase CurrentPhase { get; set; } = ConversationPhase.Greeting;
    public List<string> UnclearAspects { get; set; } = new();
    public string LastTopic { get; set; } = "";
    public DateTime LastInteraction { get; set; } = DateTime.UtcNow;
}

public enum ConversationPhase
{
    Greeting,
    QuestionAnswering,
    Clarification,
    Farewell
}
```

### **Accessibility and Inclusivity**
```csharp
public class AccessibleResponseFormatter
{
    public string FormatForAccessibility(string response, UserAccessibilityPreferences preferences)
    {
        var formatted = response;
        
        // Screen reader optimization
        if (preferences.UsesScreenReader)
        {
            formatted = OptimizeForScreenReader(formatted);
        }
        
        // Simplified language for cognitive accessibility
        if (preferences.PreferSimpleLanguage)
        {
            formatted = SimplifyLanguage(formatted);
        }
        
        // Structured format for better comprehension
        if (preferences.PreferStructuredFormat)
        {
            formatted = AddStructuralElements(formatted);
        }
        
        return formatted;
    }
    
    private string OptimizeForScreenReader(string text)
    {
        // Add proper headings and structure
        text = Regex.Replace(text, @"\*\*(.*?)\*\*", "Heading: $1"); // Convert bold to heading announcements
        text = text.Replace("•", "List item:"); // Announce list items clearly
        text = text.Replace("#", "Bug number"); // Make IDs more descriptive
        
        return text;
    }
    
    private string SimplifyLanguage(string text)
    {
        var simplifications = new Dictionary<string, string>
        {
            ["deployment"] = "release",
            ["repository"] = "code storage",
            ["prioritization"] = "ranking by importance",
            ["integration"] = "connection",
            ["authentication"] = "login verification"
        };
        
        foreach (var (complex, simple) in simplifications)
        {
            text = text.Replace(complex, simple, StringComparison.OrdinalIgnoreCase);
        }
        
        return text;
    }
    
    private string AddStructuralElements(string text)
    {
        // Add clear section breaks and numbering
        var lines = text.Split('\n');
        var structured = new StringBuilder();
        
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (string.IsNullOrEmpty(line)) continue;
            
            // Add section numbers for main points
            if (line.StartsWith("•") || line.StartsWith("-"))
            {
                structured.AppendLine($"Point {i}: {line.Substring(1).Trim()}");
            }
            else
            {
                structured.AppendLine(line);
            }
        }
        
        return structured.ToString();
    }
}

public class UserAccessibilityPreferences
{
    public bool UsesScreenReader { get; set; }
    public bool PreferSimpleLanguage { get; set; }
    public bool PreferStructuredFormat { get; set; }
    public string PreferredResponseLength { get; set; } = "medium"; // short, medium, detailed
}
```

---

## 🔧 Configuration and Environment Management

### **Environment-Specific Configuration**
```csharp
public class EnvironmentConfigurationManager
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public ChatBotConfiguration GetConfiguration()
    {
        var config = new ChatBotConfiguration();
        
        // Load base configuration
        _configuration.GetSection("ChatBot").Bind(config);
        
        // Apply environment-specific overrides
        if (_environment.IsDevelopment())
        {
            config.Settings.EnableDetailedLogging = true;
            config.Settings.CacheTimeout = TimeSpan.FromMinutes(1); // Shorter cache in dev
            config.Settings.DefaultTemperature = 0.7f; // More creative in dev
        }
        else if (_environment.IsProduction())
        {
            config.Settings.EnableDetailedLogging = false;
            config.Settings.CacheTimeout = TimeSpan.FromMinutes(30); // Longer cache in prod
            config.Settings.DefaultTemperature = 0.3f; // More consistent in prod
            config.Settings.EnableMetrics = true;
            config.Settings.EnableHealthChecks = true;
        }
        
        return config;
    }
}

// appsettings.Development.json
{
  "ChatBot": {
    "Settings": {
      "EnableDetailedLogging": true,
      "MaxTokensPerResponse": 2000,
      "ResponseTimeout": "00:01:00"
    },
    "AzureOpenAI": {
      "DeploymentName": "gpt-35-turbo" // Cheaper model for development
    }
  }
}

// appsettings.Production.json
{
  "ChatBot": {
    "Settings": {
      "EnableDetailedLogging": false,
      "MaxTokensPerResponse": 1000,
      "ResponseTimeout": "00:00:30"
    },
    "AzureOpenAI": {
      "DeploymentName": "gpt-4" // Better model for production
    }
  }
}
```

### **Health Checks and Monitoring**
```csharp
public class ChatBotHealthChecks : IHealthCheck
{
    private readonly Kernel _kernel;
    private readonly IDevOpsClient _devOpsClient;
    private readonly IServiceNowClient _serviceNowClient;
    private readonly ILogger<ChatBotHealthChecks> _logger;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var healthData = new Dictionary<string, object>();
        var issues = new List<string>();

        try
        {
            // Test AI service
            await TestAIService(healthData, issues);
            
            // Test DevOps integration
            await TestDevOpsIntegration(healthData, issues);
            
            // Test ServiceNow integration
            await TestServiceNowIntegration(healthData, issues);
            
            // Check memory usage
            CheckMemoryUsage(healthData, issues);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health check failed with exception");
            issues.Add($"Health check exception: {ex.Message}");
        }

        var status = issues.Any() ? HealthStatus.Degraded : HealthStatus.Healthy;
        var description = issues.Any() 
            ? $"Issues detected: {string.Join("; ", issues)}"
            : "All systems operational";

        return new HealthCheckResult(status, description, data: healthData);
    }

    private async Task TestAIService(Dictionary<string, object> healthData, List<string> issues)
    {
        try
        {
            var testResponse = await _kernel.InvokePromptAsync("Say 'OK'", 
                new KernelArguments(new OpenAIPromptExecutionSettings { MaxTokens = 10 }));
            
            healthData["ai_service"] = "available";
            healthData["ai_test_response"] = testResponse.ToString();
        }
        catch (Exception ex)
        {
            issues.Add($"AI service unavailable: {ex.Message}");
            healthData["ai_service"] = "unavailable";
        }
    }

    private async Task TestDevOpsIntegration(Dictionary<string, object> healthData, List<string> issues)
    {
        try
        {
            var testResult = await _devOpsClient.TestConnectionAsync();
            healthData["devops_connection"] = testResult ? "available" : "unavailable";
            
            if (!testResult)
            {
                issues.Add("DevOps API connection failed");
            }
        }
        catch (Exception ex)
        {
            issues.Add($"DevOps integration error: {ex.Message}");
            healthData["devops_connection"] = "error";
        }
    }

    private async Task TestServiceNowIntegration(Dictionary<string, object> healthData, List<string> issues)
    {
        try
        {
            var testResult = await _serviceNowClient.TestConnectionAsync();
            healthData["servicenow_connection"] = testResult ? "available" : "unavailable";
            
            if (!testResult)
            {
                issues.Add("ServiceNow API connection failed");
            }
        }
        catch (Exception ex)
        {
            issues.Add($"ServiceNow integration error: {ex.Message}");
            healthData["servicenow_connection"] = "error";
        }
    }

    private void CheckMemoryUsage(Dictionary<string, object> healthData, List<string> issues)
    {
        var gc = GC.GetTotalMemory(false);
        var memoryMB = gc / 1024 / 1024;
        
        healthData["memory_usage_mb"] = memoryMB;
        
        if (memoryMB > 1000) // 1GB threshold
        {
            issues.Add($"High memory usage: {memoryMB}MB");
        }
    }
}

// Register health checks in Startup.cs
public void ConfigureServices(IServiceCollection services)
{
    services.AddHealthChecks()
        .AddCheck<ChatBotHealthChecks>("chatbot")
        .AddCheck("ai-service", () => /* test AI service */)
        .AddCheck("devops-api", () => /* test DevOps API */)
        .AddCheck("servicenow-api", () => /* test ServiceNow API */);
}
```

---

## 🎯 Production Deployment Best Practices

### **Configuration Validation**
```csharp
public class ConfigurationValidator
{
    public void ValidateConfiguration(ChatBotConfiguration config)
    {
        var errors = new List<string>();

        // Validate required settings
        if (string.IsNullOrEmpty(config.AzureOpenAI.Endpoint))
            errors.Add("Azure OpenAI endpoint is required");
            
        if (string.IsNullOrEmpty(config.AzureOpenAI.DeploymentName))
            errors.Add("Azure OpenAI deployment name is required");
            
        if (string.IsNullOrEmpty(config.DevOps.OrganizationUrl))
            errors.Add("DevOps organization URL is required");

        // Validate URLs
        if (!Uri.TryCreate(config.AzureOpenAI.Endpoint, UriKind.Absolute, out _))
            errors.Add("Invalid Azure OpenAI endpoint URL");
            
        if (!Uri.TryCreate(config.DevOps.OrganizationUrl, UriKind.Absolute, out _))
            errors.Add("Invalid DevOps organization URL");

        // Validate settings ranges
        if (config.Settings.MaxTokensPerResponse <= 0 || config.Settings.MaxTokensPerResponse > 4000)
            errors.Add("MaxTokensPerResponse must be between 1 and 4000");
            
        if (config.Settings.DefaultTemperature < 0 || config.Settings.DefaultTemperature > 2)
            errors.Add("DefaultTemperature must be between 0 and 2");

        if (errors.Any())
        {
            throw new ConfigurationException($"Configuration validation failed:\n{string.Join("\n", errors)}");
        }
    }
}

public class ConfigurationException : Exception
{
    public ConfigurationException(string message) : base(message) { }
}
```

### **Startup and Initialization**
```csharp
public class ChatBotStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // Validate configuration early
        var config = configuration.GetSection("ChatBot").Get<ChatBotConfiguration>()
            ?? throw new ConfigurationException("ChatBot configuration section missing");
        
        var validator = new ConfigurationValidator();
        validator.ValidateConfiguration(config);
        
        // Register configuration
        services.Configure<ChatBotConfiguration>(configuration.GetSection("ChatBot"));
        
        // Core services
        services.AddKernel();
        services.AddAzureOpenAIChatCompletion(
            config.AzureOpenAI.DeploymentName,
            config.AzureOpenAI.Endpoint,
            config.AzureOpenAI.ApiKey);
        
        // Application services
        services.AddScoped<IChatBotService, ChatBotService>();
        services.AddScoped<IConversationManager, ConversationManager>();
        services.AddSingleton<IMemoryCache, MemoryCache>();
        
        // HTTP clients with policies
        OptimizedHttpClientManager.ConfigureHttpClients(services, configuration);
        
        // Monitoring and telemetry
        services.AddApplicationInsightsTelemetry();
        services.AddSingleton<ITelemetryService, TelemetryService>();
        
        // Health checks
        services.AddHealthChecks()
            .AddCheck<ChatBotHealthChecks>("chatbot");
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseExceptionHandler("/Error");
            app.UseHsts();
        }
        
        app.UseHttpsRedirection();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        
        // Health check endpoint
        app.UseHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = async (context, report) =>
            {
                context.Response.ContentType = "application/json";
                var response = JsonSerializer.Serialize(new
                {
                    status = report.Status.ToString(),
                    checks = report.Entries.ToDictionary(
                        kvp => kvp.Key,
                        kvp => new { 
                            status = kvp.Value.Status.ToString(),
                            description = kvp.Value.Description,
                            data = kvp.Value.Data
                        })
                });
                await context.Response.WriteAsync(response);
            }
        });
        
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
    }
}
```

---

## 📈 Performance Monitoring and Optimization

### **Performance Metrics Collection**
```csharp
public class PerformanceCollector
{
    private readonly ITelemetryService _telemetry;
    private readonly ILogger<PerformanceCollector> _logger;
    private readonly ConcurrentDictionary<string, OperationStats> _stats = new();

    public class OperationStats
    {
        public int CallCount { get; set; }
        public double TotalDurationMs { get; set; }
        public double MinDurationMs { get; set; } = double.MaxValue;
        public double MaxDurationMs { get; set; }
        public int ErrorCount { get; set; }
        
        public double AverageDurationMs => CallCount > 0 ? TotalDurationMs / CallCount : 0;
        public double ErrorRate => CallCount > 0 ? (double)ErrorCount / CallCount : 0;
    }

    public async Task<T> MeasureAsync<T>(string operationName, Func<Task<T>> operation)
    {
        var stopwatch = Stopwatch.StartNew();
        var success = false;
        
        try
        {
            var result = await operation();
            success = true;
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Operation {OperationName} failed", operationName);
            throw;
        }
        finally
        {
            stopwatch.Stop();
            RecordMetrics(operationName, stopwatch.Elapsed.TotalMilliseconds, success);
        }
    }

    private void RecordMetrics(string operationName, double durationMs, bool success)
    {
        _stats.AddOrUpdate(operationName, 
            new OperationStats 
            { 
                CallCount = 1, 
                TotalDurationMs = durationMs,
                MinDurationMs = durationMs,
                MaxDurationMs = durationMs,
                ErrorCount = success ? 0 : 1
            },
            (key, existing) => 
            {
                existing.CallCount++;
                existing.TotalDurationMs += durationMs;
                existing.MinDurationMs = Math.Min(existing.MinDurationMs, durationMs);
                existing.MaxDurationMs = Math.Max(existing.MaxDurationMs, durationMs);
                if (!success) existing.ErrorCount++;
                return existing;
            });

        // Send to telemetry
        _telemetry.TrackMetric($"{operationName}_duration", durationMs);
        _telemetry.TrackMetric($"{operationName}_success", success ? 1 : 0);
    }

    public Dictionary<string, OperationStats> GetStatsSummary()
    {
        return _stats.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
    }

    public void LogPerformanceSummary()
    {
        _logger.LogInformation("Performance Summary:");
        foreach (var (operation, stats) in _stats)
        {
            _logger.LogInformation("{Operation}: {CallCount} calls, avg {AvgDuration:F1}ms, {ErrorRate:P1} error rate",
                operation, stats.CallCount, stats.AverageDurationMs, stats.ErrorRate);
        }
    }
}
```

---

## 🎯 Best Practices Summary

### **✅ Architecture Do's**
- **Use dependency injection** for testable, maintainable code
- **Separate concerns** into focused services and interfaces
- **Implement proper error handling** with user-friendly messages
- **Use structured logging** for debugging and monitoring
- **Design for scalability** from the beginning

### **✅ Security Do's**
- **Sanitize all user inputs** to prevent prompt injection
- **Use secure credential management** (Azure Key Vault, user secrets)
- **Never log sensitive information** like API keys or passwords
- **Implement rate limiting** to prevent abuse
- **Validate all configuration** at startup

### **✅ Performance Do's**
- **Cache responses** where appropriate to reduce AI API calls
- **Use async/await properly** to avoid blocking threads
- **Implement connection pooling** for external APIs
- **Monitor token usage** and optimize for cost
- **Use circuit breakers** to handle service failures gracefully

### **✅ User Experience Do's**
- **Design conversational flows** that feel natural
- **Provide helpful error messages** that guide users
- **Remember conversation context** for continuity
- **Offer progressive disclosure** based on user expertise
- **Support accessibility needs** with proper formatting

### **❌ Common Anti-Patterns to Avoid**

#### **Poor Error Handling**
```csharp
// ❌ Don't do this
try
{
    var response = await aiService.GetResponse(input);
    return response;
}
catch (Exception ex)
{
    return ex.Message; // Exposes technical details to users
}

// ✅ Do this instead
try
{
    var response = await aiService.GetResponse(input);
    return response;
}
catch (Exception ex)
{
    _logger.LogError(ex, "AI service failed for user input");
    return "I'm experiencing technical difficulties. Please try again.";
}
```

#### **Ignoring Token Limits**
```csharp
// ❌ Don't do this
foreach (var item in items) // Could be 1000+ items
{
    prompt += $"Item: {item.Description}\n"; // Unlimited prompt growth
}

// ✅ Do this instead
var limitedItems = items.Take(20); // Reasonable limit
var prompt = "Items to analyze:\n" + string.Join("\n", 
    limitedItems.Select((item, index) => $"{index + 1}. {item.Description}"));
```

#### **Blocking Operations**
```csharp
// ❌ Don't do this
public string ProcessMessage(string input)
{
    return ProcessMessageAsync(input).Result; // Blocks thread
}

// ✅ Do this instead
public async Task<string> ProcessMessageAsync(string input)
{
    return await aiService.GetResponseAsync(input); // Proper async
}
```

---

## 🎓 Knowledge Check

### **Self-Assessment Questions**
1. **Architecture**: How would you structure a ChatBot to handle multiple AI providers?
2. **Security**: What steps would you take to prevent prompt injection attacks?
3. **Performance**: How would you optimize token usage for cost-sensitive applications?
4. **Testing**: How do you test AI components that have non-deterministic outputs?
5. **Monitoring**: What metrics are most important for a production ChatBot?

### **Practical Exercise**
Build a ChatBot component that demonstrates:
- Proper error handling with user-friendly messages
- Caching to optimize API calls
- Rate limiting to prevent abuse
- Structured logging for debugging
- Configuration validation at startup

---

## 🚀 Production Readiness Checklist

### **Before Deploying to Production**
- [ ] **Security Review**: Input sanitization, credential management, audit logging
- [ ] **Performance Testing**: Load testing, token usage optimization, response times
- [ ] **Error Handling**: Graceful degradation, user-friendly error messages
- [ ] **Monitoring Setup**: Application Insights, health checks, alerting
- [ ] **Documentation**: API documentation, troubleshooting guides, runbooks
- [ ] **Backup Strategy**: Conversation data backup, disaster recovery plan
- [ ] **Compliance Review**: Data privacy, retention policies, audit requirements

### **Deployment Configuration**
```csharp
// Production-ready startup configuration
public void ConfigureProductionServices(IServiceCollection services, IConfiguration configuration)
{
    // Validate configuration
    var configValidator = new ConfigurationValidator();
    var config = configuration.GetSection("ChatBot").Get<ChatBotConfiguration>();
    configValidator.ValidateConfiguration(config);
    
    // Core services with production settings
    services.Configure<ChatBotConfiguration>(configuration.GetSection("ChatBot"));
    services.AddKernel();
    services.AddAzureOpenAIChatCompletion(/* production config */);
    
    // Production-grade features
    services.AddMemoryCache(options =>
    {
        options.SizeLimit = 1000; // Limit cache size
        options.CompactionPercentage = 0.25; // Cleanup threshold
    });
    
    services.AddApplicationInsightsTelemetry();
    services.AddHealthChecks().AddCheck<ChatBotHealthChecks>("chatbot");
    
    // Rate limiting
    services.AddSingleton<IRateLimiter, TokenBucketRateLimiter>();
    
    // Security
    services.AddAuthentication(/* your auth scheme */);
    services.AddAuthorization();
}
```

---

## 🎯 Key Takeaways

### **Professional AI Development**
- **Treat AI as infrastructure** - apply the same engineering rigor as any other system component
- **Design for failure** - AI services can be unreliable, plan accordingly
- **Monitor everything** - token usage, response times, error rates, user satisfaction
- **Secure by design** - never trust user input, always validate and sanitize
- **Test thoroughly** - unit tests, integration tests, and user acceptance testing

### **ChatBot-Specific Patterns**
- **Conversation memory** is essential for natural interactions
- **Progressive disclosure** adapts complexity to user needs
- **Graceful error handling** maintains user trust when things go wrong
- **Cost optimization** makes AI applications financially sustainable
- **User experience** should feel natural and helpful, not robotic

### **Ready for Next Level**
You now have the foundational knowledge to build professional-grade AI ChatBots. The patterns and practices covered here will serve you well as you move into more advanced topics like multi-agent systems and production deployment.

---

## 📚 Next Steps

### **Continue Your Learning Journey**
1. **[Exercises](./exercises.md)** - Apply these practices hands-on
2. **[Level 3: DevOps Integration](../03-devops-integration/)** - Build real Azure DevOps connectivity
3. **[Level 4: ServiceNow Integration](../04-servicenow-integration/)** - Add ServiceNow capabilities
4. **[Level 5: Advanced Systems](../05-advanced-systems/)** - Multi-agent patterns
5. **[Level 6: Production Deployment](../06-production-deployment/)** - Enterprise deployment

### **Resources for Deeper Learning**
- **Microsoft Semantic Kernel Documentation**: [aka.ms/semantic-kernel](https://aka.ms/semantic-kernel)
- **Azure OpenAI Best Practices**: [docs.microsoft.com](https://docs.microsoft.com)
- **Enterprise AI Patterns**: Microsoft Architecture Center
- **Cost Optimization Guide**: Azure OpenAI pricing documentation

---

**🎉 Congratulations! You now understand professional AI ChatBot development practices.**

**Next Step**: [Hands-On Exercises](./exercises.md) →
