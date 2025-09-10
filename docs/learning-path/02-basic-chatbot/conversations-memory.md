# 🧠 Conversation Memory

Conversation memory is what makes your ChatBot feel intelligent and personalized. Without it, every interaction would start from scratch. With proper memory management, your bot can reference previous discussions, build on earlier context, and provide a seamless user experience.

## 🎯 Learning Objectives

By the end of this section, you will:
- ✅ Understand different types of memory in AI applications
- ✅ Implement conversation history using Semantic Kernel's ChatHistory
- ✅ Manage context windows and token limits effectively
- ✅ Build persistent memory across sessions
- ✅ Handle memory cleanup and optimization
- ✅ Create personalized experiences using stored context

## ⏱️ Time Investment
**Estimated Time**: 60-75 minutes

---

## 🤔 Why Memory Matters

### **Without Memory**
```
User: "How many bugs are assigned to Steve?"
Bot: "Steve has 3 bugs: Bug123, Bug456, Bug789"

User: "What about high priority ones?"
Bot: "I don't have context about what you're referring to. Could you provide more details?"
```

### **With Memory**
```
User: "How many bugs are assigned to Steve?"
Bot: "Steve has 3 bugs: Bug123, Bug456, Bug789"

User: "What about high priority ones?"
Bot: "From Steve's 3 bugs I mentioned, 2 are high priority: Bug123 and Bug456."
```

### **The Difference**
Memory enables:
- **Context Continuation**: Understanding references to previous topics
- **Personalization**: Learning user preferences and patterns
- **Efficiency**: Avoiding repeated questions
- **Natural Conversation**: Human-like interaction flow

---

## 🧩 Types of Memory

### **1. Short-Term Memory (Conversation History)**
Remembers the current conversation session.

```csharp
public class ShortTermMemory
{
    private readonly ChatHistory _chatHistory;
    
    public ShortTermMemory()
    {
        _chatHistory = new ChatHistory();
        
        // Set assistant personality
        _chatHistory.AddSystemMessage("""
            You are a helpful DevOps assistant. Remember our conversation 
            and reference previous topics when relevant.
            """);
    }
    
    public async Task<string> ProcessMessage(string userInput)
    {
        // Add user message to history
        _chatHistory.AddUserMessage(userInput);
        
        // Get response with full context
        var response = await _kernel.GetRequiredService<IChatCompletionService>()
            .GetChatMessageContentAsync(_chatHistory);
        
        // Add response to history for future context
        _chatHistory.AddAssistantMessage(response.Content);
        
        return response.Content;
    }
}
```

### **2. Session Memory (Temporary Persistence)**
Remembers information within a user session (until they close the app).

```csharp
public class SessionMemory
{
    private readonly Dictionary<string, object> _sessionData = new();
    private readonly List<string> _topicsDiscussed = new();
    
    public void RememberFact(string key, object value)
    {
        _sessionData[key] = value;
    }
    
    public T? GetFact<T>(string key)
    {
        return _sessionData.TryGetValue(key, out var value) ? (T)value : default;
    }
    
    public void AddTopic(string topic)
    {
        if (!_topicsDiscussed.Contains(topic))
        {
            _topicsDiscussed.Add(topic);
        }
    }
    
    public List<string> GetRecentTopics(int count = 3)
    {
        return _topicsDiscussed.TakeLast(count).ToList();
    }
}
```

### **3. Long-Term Memory (Persistent Storage)**
Remembers user preferences and information across sessions.

```csharp
public class LongTermMemory
{
    private readonly string _userDataPath;
    
    public LongTermMemory(string userId)
    {
        _userDataPath = Path.Combine("userdata", $"{userId}.json");
        Directory.CreateDirectory(Path.GetDirectoryName(_userDataPath)!);
    }
    
    public async Task<UserProfile> LoadUserProfile()
    {
        if (!File.Exists(_userDataPath))
        {
            return new UserProfile();
        }
        
        var json = await File.ReadAllTextAsync(_userDataPath);
        return JsonSerializer.Deserialize<UserProfile>(json) ?? new UserProfile();
    }
    
    public async Task SaveUserProfile(UserProfile profile)
    {
        var json = JsonSerializer.Serialize(profile, new JsonSerializerOptions 
        { 
            WriteIndented = true 
        });
        await File.WriteAllTextAsync(_userDataPath, json);
    }
}

public class UserProfile
{
    public string Name { get; set; } = "";
    public string PreferredName { get; set; } = "";
    public string ExperienceLevel { get; set; } = "intermediate";
    public List<string> FavoriteProjects { get; set; } = new();
    public Dictionary<string, string> Preferences { get; set; } = new();
    public DateTime LastSeenAt { get; set; }
    public int TotalInteractions { get; set; }
}
```

---

## 🔄 Implementing Conversation Memory

### **Basic ChatHistory Implementation**
```csharp
public class BasicChatBot
{
    private readonly Kernel _kernel;
    private readonly ChatHistory _chatHistory;
    private readonly ILogger<BasicChatBot> _logger;

    public BasicChatBot(Kernel kernel, ILogger<BasicChatBot> logger)
    {
        _kernel = kernel;
        _logger = logger;
        _chatHistory = new ChatHistory();
        
        InitializeBot();
    }

    private void InitializeBot()
    {
        _chatHistory.AddSystemMessage("""
            You are a friendly DevOps assistant. Your capabilities include:
            - Answering questions about Azure DevOps and ServiceNow
            - Helping with general software development topics
            - Remembering our conversation context
            
            Always:
            - Be helpful and professional
            - Reference previous conversation when relevant
            - Ask clarifying questions if something is unclear
            - Admit when you don't know something
            """);
    }

    public async Task<string> ChatAsync(string userInput)
    {
        try
        {
            _logger.LogInformation("Processing user input: {UserInput}", userInput);
            
            // Add user message to conversation history
            _chatHistory.AddUserMessage(userInput);
            
            // Get AI response with full conversation context
            var chatService = _kernel.GetRequiredService<IChatCompletionService>();
            var response = await chatService.GetChatMessageContentAsync(_chatHistory);
            
            // Add AI response to history for future reference
            _chatHistory.AddAssistantMessage(response.Content ?? "");
            
            _logger.LogInformation("Generated response: {Response}", response.Content);
            
            return response.Content ?? "I'm sorry, I couldn't generate a response.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat message");
            return "I'm experiencing technical difficulties. Please try again.";
        }
    }
    
    public void ClearConversation()
    {
        _chatHistory.Clear();
        InitializeBot(); // Re-add system message
    }
    
    public int GetConversationLength()
    {
        return _chatHistory.Count;
    }
}
```

### **Advanced Memory Management**
```csharp
public class AdvancedMemoryManager
{
    private readonly ChatHistory _chatHistory;
    private readonly Dictionary<string, object> _contextStore;
    private readonly int _maxHistoryLength;
    
    public AdvancedMemoryManager(int maxHistoryLength = 50)
    {
        _chatHistory = new ChatHistory();
        _contextStore = new Dictionary<string, object>();
        _maxHistoryLength = maxHistoryLength;
    }

    public async Task<string> ProcessWithMemory(string userInput, Kernel kernel)
    {
        // Extract important entities from user input
        await ExtractAndStoreEntities(userInput, kernel);
        
        // Manage conversation history length
        ManageHistoryLength();
        
        // Add relevant context to prompt
        var contextualPrompt = BuildContextualPrompt(userInput);
        
        // Process with AI
        _chatHistory.AddUserMessage(contextualPrompt);
        var response = await kernel.GetRequiredService<IChatCompletionService>()
            .GetChatMessageContentAsync(_chatHistory);
        
        _chatHistory.AddAssistantMessage(response.Content);
        
        return response.Content;
    }
    
    private async Task ExtractAndStoreEntities(string userInput, Kernel kernel)
    {
        var extractionPrompt = $"""
            Extract important entities from this message and return as JSON:
            Message: {userInput}
            
            Look for: person names, bug IDs, project names, dates, priorities.
            Format: {{"entities": [{{"type": "person", "value": "Steve"}}, ...]}}
            """;
        
        try
        {
            var extraction = await kernel.InvokePromptAsync(extractionPrompt);
            var entities = JsonSerializer.Deserialize<EntityExtraction>(extraction.ToString());
            
            foreach (var entity in entities?.Entities ?? new List<Entity>())
            {
                _contextStore[$"last_{entity.Type}"] = entity.Value;
            }
        }
        catch (Exception ex)
        {
            // Entity extraction failed - continue without it
            Console.WriteLine($"Entity extraction failed: {ex.Message}");
        }
    }
    
    private void ManageHistoryLength()
    {
        // Keep conversation within token limits
        if (_chatHistory.Count > _maxHistoryLength)
        {
            // Remove oldest user/assistant pairs, keep system message
            var systemMessages = _chatHistory.Where(m => m.Role == AuthorRole.System).ToList();
            var recentMessages = _chatHistory.Where(m => m.Role != AuthorRole.System)
                .TakeLast(_maxHistoryLength - systemMessages.Count).ToList();
            
            _chatHistory.Clear();
            systemMessages.ForEach(m => _chatHistory.Add(m));
            recentMessages.ForEach(m => _chatHistory.Add(m));
        }
    }
    
    private string BuildContextualPrompt(string userInput)
    {
        var contextBuilder = new StringBuilder();
        
        // Add relevant stored context
        if (_contextStore.ContainsKey("last_person"))
        {
            contextBuilder.AppendLine($"Recent person mentioned: {_contextStore["last_person"]}");
        }
        if (_contextStore.ContainsKey("last_project"))
        {
            contextBuilder.AppendLine($"Recent project mentioned: {_contextStore["last_project"]}");
        }
        
        // Add user input
        contextBuilder.AppendLine($"Current request: {userInput}");
        
        return contextBuilder.ToString();
    }
}

public class EntityExtraction
{
    public List<Entity> Entities { get; set; } = new();
}

public class Entity
{
    public string Type { get; set; } = "";
    public string Value { get; set; } = "";
}
```

---

## 🎯 Memory Patterns for ChatBots

### **Pattern 1: Conversation Summarization**
When conversation gets too long, summarize key points.

```csharp
public class ConversationSummarizer
{
    public async Task<string> SummarizeConversation(ChatHistory chatHistory, Kernel kernel)
    {
        var messages = chatHistory.Where(m => m.Role != AuthorRole.System)
            .Select(m => $"{m.Role}: {m.Content}")
            .ToList();
        
        var conversationText = string.Join("\n", messages);
        
        var summaryPrompt = $"""
            Summarize the key points from this conversation:
            
            {conversationText}
            
            Focus on:
            - Main topics discussed
            - Important facts or decisions
            - Unresolved questions or issues
            - Context needed for future conversation
            
            Format as bullet points for easy reference.
            """;
        
        var summary = await kernel.InvokePromptAsync(summaryPrompt);
        return summary.ToString();
    }

    public async Task<ChatHistory> CompressHistory(ChatHistory originalHistory, Kernel kernel)
    {
        var summary = await SummarizeConversation(originalHistory, kernel);
        
        var compressedHistory = new ChatHistory();
        
        // Keep system message
        var systemMessage = originalHistory.FirstOrDefault(m => m.Role == AuthorRole.System);
        if (systemMessage != null)
        {
            compressedHistory.Add(systemMessage);
        }
        
        // Add summary as context
        compressedHistory.AddSystemMessage($"Previous conversation summary: {summary}");
        
        // Keep recent messages (last 10)
        var recentMessages = originalHistory.TakeLast(10);
        foreach (var message in recentMessages)
        {
            compressedHistory.Add(message);
        }
        
        return compressedHistory;
    }
}
```

### **Pattern 2: Topic-Based Memory**
Track conversation topics and switch context smoothly.

```csharp
public class TopicBasedMemory
{
    private readonly Dictionary<string, TopicContext> _topics = new();
    private string _currentTopic = "general";

    public class TopicContext
    {
        public string Name { get; set; } = "";
        public List<ChatMessageContent> Messages { get; set; } = new();
        public Dictionary<string, object> Facts { get; set; } = new();
        public DateTime LastAccessed { get; set; }
    }

    public async Task<string> ProcessMessage(string userInput, Kernel kernel)
    {
        // Detect topic change
        var newTopic = await DetectTopic(userInput, kernel);
        
        if (newTopic != _currentTopic)
        {
            await SwitchTopic(newTopic, kernel);
        }
        
        // Add to current topic context
        _topics[_currentTopic].Messages.Add(new ChatMessageContent(AuthorRole.User, userInput));
        _topics[_currentTopic].LastAccessed = DateTime.UtcNow;
        
        // Build context-aware prompt
        var prompt = BuildTopicContextPrompt(userInput);
        var response = await kernel.InvokePromptAsync(prompt);
        
        _topics[_currentTopic].Messages.Add(new ChatMessageContent(AuthorRole.Assistant, response.ToString()));
        
        return response.ToString();
    }
    
    private async Task<string> DetectTopic(string userInput, Kernel kernel)
    {
        var topicPrompt = $"""
            Classify this message into one of these topics:
            - bugs: Questions about bugs, defects, issues
            - deployments: Questions about releases, deployments, builds
            - general: General conversation or other topics
            
            Message: {userInput}
            
            Respond with just the topic name.
            """;
        
        var topic = await kernel.InvokePromptAsync(topicPrompt);
        return topic.ToString().Trim().ToLower();
    }
    
    private async Task SwitchTopic(string newTopic, Kernel kernel)
    {
        if (!_topics.ContainsKey(newTopic))
        {
            _topics[newTopic] = new TopicContext { Name = newTopic };
        }
        
        _currentTopic = newTopic;
    }
    
    private string BuildTopicContextPrompt(string userInput)
    {
        var context = _topics[_currentTopic];
        var recentMessages = context.Messages.TakeLast(6).ToList(); // Last 3 exchanges
        
        var promptBuilder = new StringBuilder();
        promptBuilder.AppendLine($"Current topic: {_currentTopic}");
        
        if (recentMessages.Any())
        {
            promptBuilder.AppendLine("Recent conversation:");
            foreach (var msg in recentMessages)
            {
                promptBuilder.AppendLine($"{msg.Role}: {msg.Content}");
            }
        }
        
        promptBuilder.AppendLine($"User: {userInput}");
        
        return promptBuilder.ToString();
    }
}
```

### **Pattern 3: Fact-Based Memory**
Store and retrieve specific facts about users and their work.

```csharp
public class FactBasedMemory
{
    private readonly Dictionary<string, UserFacts> _userFacts = new();

    public class UserFacts
    {
        public string UserId { get; set; } = "";
        public Dictionary<string, string> PersonalInfo { get; set; } = new();
        public List<string> PreferredProjects { get; set; } = new();
        public Dictionary<string, DateTime> LastAsked { get; set; } = new();
        public List<string> ExpertiseAreas { get; set; } = new();
    }

    public async Task LearnFromConversation(string userId, string userInput, string aiResponse, Kernel kernel)
    {
        if (!_userFacts.ContainsKey(userId))
        {
            _userFacts[userId] = new UserFacts { UserId = userId };
        }

        var facts = _userFacts[userId];
        
        // Extract learnable facts
        var learningPrompt = $"""
            From this conversation exchange, extract facts about the user:
            
            User said: {userInput}
            Assistant said: {aiResponse}
            
            Look for:
            - Projects they work on
            - Their role or responsibilities  
            - Areas of expertise or interest
            - Preferences for information format
            
            Return as JSON: {{"facts": [{{"type": "project", "value": "ProjectName"}}, ...]}}
            """;
        
        try
        {
            var extraction = await kernel.InvokePromptAsync(learningPrompt);
            var learnedFacts = JsonSerializer.Deserialize<FactExtraction>(extraction.ToString());
            
            foreach (var fact in learnedFacts?.Facts ?? new List<Fact>())
            {
                StoreFact(userId, fact.Type, fact.Value);
            }
        }
        catch (Exception ex)
        {
            // Learning failed - continue without it
            Console.WriteLine($"Fact learning failed: {ex.Message}");
        }
    }
    
    public void StoreFact(string userId, string factType, string factValue)
    {
        var facts = _userFacts[userId];
        
        switch (factType.ToLower())
        {
            case "project":
                if (!facts.PreferredProjects.Contains(factValue))
                    facts.PreferredProjects.Add(factValue);
                break;
            case "expertise":
                if (!facts.ExpertiseAreas.Contains(factValue))
                    facts.ExpertiseAreas.Add(factValue);
                break;
            default:
                facts.PersonalInfo[factType] = factValue;
                break;
        }
    }
    
    public string GetPersonalizedContext(string userId)
    {
        if (!_userFacts.TryGetValue(userId, out var facts))
            return "";
        
        var contextBuilder = new StringBuilder();
        
        if (facts.PreferredProjects.Any())
        {
            contextBuilder.AppendLine($"User works on projects: {string.Join(", ", facts.PreferredProjects)}");
        }
        
        if (facts.ExpertiseAreas.Any())
        {
            contextBuilder.AppendLine($"User expertise: {string.Join(", ", facts.ExpertiseAreas)}");
        }
        
        return contextBuilder.ToString();
    }
}

public class FactExtraction
{
    public List<Fact> Facts { get; set; } = new();
}

public class Fact  
{
    public string Type { get; set; } = "";
    public string Value { get; set; } = "";
}
```

---

## 🎛️ Memory Configuration and Optimization

### **Token Usage Monitoring**
```csharp
public class TokenAwareMemory
{
    private readonly ChatHistory _chatHistory;
    private readonly Dictionary<string, object> _contextStore;
    private readonly int _maxTokens;
    private readonly int _reserveTokens;
    
    public TokenAwareMemory(int maxTokens = 8000, int reserveTokens = 2000)
    {
        _chatHistory = new ChatHistory();
        _contextStore = new Dictionary<string, object>();
        _maxTokens = maxTokens;
        _reserveTokens = reserveTokens;
    }

    public async Task<ChatHistory> GetOptimizedHistory()
    {
        var estimatedTokens = EstimateTokenCount(_chatHistory);
        
        if (estimatedTokens <= _maxTokens - _reserveTokens)
        {
            return _chatHistory; // Current history fits within limits
        }
        
        // Need to optimize history
        return await OptimizeHistory();
    }
    
    private async Task<ChatHistory> OptimizeHistory()
    {
        var optimizedHistory = new ChatHistory();
        
        // Always keep system message
        var systemMessage = _chatHistory.FirstOrDefault(m => m.Role == AuthorRole.System);
        if (systemMessage != null)
        {
            optimizedHistory.Add(systemMessage);
        }
        
        // Summarize old messages if history is too long
        if (_chatHistory.Count > 20)
        {
            var oldMessages = _chatHistory.Skip(1).Take(_chatHistory.Count - 10).ToList();
            var summary = await SummarizeMessages(oldMessages);
            optimizedHistory.AddSystemMessage($"Previous conversation summary: {summary}");
        }
        
        // Keep recent messages (last 10)
        var recentMessages = _chatHistory.TakeLast(10);
        foreach (var message in recentMessages)
        {
            optimizedHistory.Add(message);
        }
        
        return optimizedHistory;
    }
    
    private int EstimateTokenCount(ChatHistory history)
    {
        // Rough estimate: 1 token ≈ 4 characters for English text
        var totalCharacters = history.Sum(m => m.Content?.Length ?? 0);
        return totalCharacters / 4;
    }
    
    private async Task<string> SummarizeMessages(List<ChatMessageContent> messages)
    {
        var conversationText = string.Join("\n", 
            messages.Select(m => $"{m.Role}: {m.Content}"));
        
        var summaryPrompt = $"""
            Summarize this conversation in 2-3 sentences, focusing on:
            - Key topics discussed
            - Important facts mentioned
            - Any unresolved questions
            
            Conversation:
            {conversationText}
            """;
        
        var summary = await kernel.InvokePromptAsync(summaryPrompt);
        return summary.ToString();
    }
}
```

---

## 💾 Memory Persistence Strategies

### **File-Based Memory Storage**
```csharp
public class FileBasedMemoryStore
{
    private readonly string _storageDirectory;
    private readonly ILogger<FileBasedMemoryStore> _logger;
    
    public FileBasedMemoryStore(string storageDirectory, ILogger<FileBasedMemoryStore> logger)
    {
        _storageDirectory = storageDirectory;
        _logger = logger;
        Directory.CreateDirectory(_storageDirectory);
    }

    public async Task SaveConversationAsync(string userId, ChatHistory chatHistory)
    {
        try
        {
            var filePath = Path.Combine(_storageDirectory, $"{userId}_conversation.json");
            
            var conversationData = new ConversationStorage
            {
                UserId = userId,
                LastUpdated = DateTime.UtcNow,
                Messages = chatHistory.Select(m => new StoredMessage
                {
                    Role = m.Role.ToString(),
                    Content = m.Content ?? "",
                    Timestamp = DateTime.UtcNow
                }).ToList()
            };
            
            var json = JsonSerializer.Serialize(conversationData, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            
            await File.WriteAllTextAsync(filePath, json);
            _logger.LogInformation("Saved conversation for user {UserId}", userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save conversation for user {UserId}", userId);
        }
    }

    public async Task<ChatHistory?> LoadConversationAsync(string userId)
    {
        try
        {
            var filePath = Path.Combine(_storageDirectory, $"{userId}_conversation.json");
            
            if (!File.Exists(filePath))
            {
                return null;
            }
            
            var json = await File.ReadAllTextAsync(filePath);
            var conversationData = JsonSerializer.Deserialize<ConversationStorage>(json);
            
            if (conversationData == null)
                return null;
            
            var chatHistory = new ChatHistory();
            foreach (var message in conversationData.Messages)
            {
                var role = Enum.Parse<AuthorRole>(message.Role);
                chatHistory.Add(new ChatMessageContent(role, message.Content));
            }
            
            _logger.LogInformation("Loaded conversation for user {UserId} with {MessageCount} messages", 
                userId, chatHistory.Count);
            
            return chatHistory;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load conversation for user {UserId}", userId);
            return null;
        }
    }
}

public class ConversationStorage
{
    public string UserId { get; set; } = "";
    public DateTime LastUpdated { get; set; }
    public List<StoredMessage> Messages { get; set; } = new();
}

public class StoredMessage
{
    public string Role { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime Timestamp { get; set; }
}
```

### **Database-Based Memory Storage**
```csharp
public class DatabaseMemoryStore
{
    private readonly string _connectionString;
    private readonly ILogger<DatabaseMemoryStore> _logger;

    public DatabaseMemoryStore(string connectionString, ILogger<DatabaseMemoryStore> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    public async Task SaveConversationAsync(string userId, ChatHistory chatHistory)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        
        // Clear existing conversation
        await connection.ExecuteAsync(
            "DELETE FROM ChatMessages WHERE UserId = @UserId", 
            new { UserId = userId });
        
        // Save new messages
        foreach (var message in chatHistory)
        {
            await connection.ExecuteAsync("""
                INSERT INTO ChatMessages (UserId, Role, Content, Timestamp)
                VALUES (@UserId, @Role, @Content, @Timestamp)
                """, new
                {
                    UserId = userId,
                    Role = message.Role.ToString(),
                    Content = message.Content ?? "",
                    Timestamp = DateTime.UtcNow
                });
        }
        
        _logger.LogInformation("Saved {MessageCount} messages for user {UserId}", 
            chatHistory.Count, userId);
    }

    public async Task<ChatHistory?> LoadConversationAsync(string userId)
    {
        using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        
        var messages = await connection.QueryAsync<StoredMessage>("""
            SELECT Role, Content, Timestamp 
            FROM ChatMessages 
            WHERE UserId = @UserId 
            ORDER BY Timestamp
            """, new { UserId = userId });
        
        if (!messages.Any())
            return null;
        
        var chatHistory = new ChatHistory();
        foreach (var message in messages)
        {
            var role = Enum.Parse<AuthorRole>(message.Role);
            chatHistory.Add(new ChatMessageContent(role, message.Content));
        }
        
        return chatHistory;
    }
}
```

---

## 🧹 Memory Cleanup and Maintenance

### **Automatic Memory Management**
```csharp
public class MemoryMaintenanceService
{
    private readonly IMemoryStore _memoryStore;
    private readonly ILogger<MemoryMaintenanceService> _logger;

    public async Task RunMaintenanceAsync()
    {
        await CleanupOldConversations();
        await CompressLongConversations();
        await AnalyzeMemoryUsage();
    }

    private async Task CleanupOldConversations()
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-30); // Keep conversations for 30 days
        
        try
        {
            var deletedCount = await _memoryStore.DeleteConversationsBefore(cutoffDate);
            _logger.LogInformation("Cleaned up {DeletedCount} old conversations", deletedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cleanup old conversations");
        }
    }

    private async Task CompressLongConversations()
    {
        var longConversations = await _memoryStore.GetConversationsLongerThan(50);
        
        foreach (var (userId, conversation) in longConversations)
        {
            try
            {
                var compressed = await CompressConversation(conversation);
                await _memoryStore.SaveConversationAsync(userId, compressed);
                
                _logger.LogInformation("Compressed conversation for user {UserId}", userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to compress conversation for user {UserId}", userId);
            }
        }
    }

    private async Task<ChatHistory> CompressConversation(ChatHistory original)
    {
        // Keep first few and last few messages, summarize the middle
        var compressed = new ChatHistory();
        
        // Keep system message and first 5 exchanges
        compressed.AddRange(original.Take(11)); // System + 5 pairs of user/assistant
        
        // Summarize middle section if it exists
        if (original.Count > 21) // More than 10 exchanges + system message
        {
            var middleSection = original.Skip(11).Take(original.Count - 21);
            var summary = await SummarizeSection(middleSection);
            compressed.AddSystemMessage($"[Previous conversation summary: {summary}]");
        }
        
        // Keep last 5 exchanges
        compressed.AddRange(original.TakeLast(10)); // Last 5 pairs
        
        return compressed;
    }
}
```

### **Memory Analytics**
```csharp
public class MemoryAnalytics
{
    public class MemoryStats
    {
        public int TotalUsers { get; set; }
        public int TotalConversations { get; set; }
        public int AverageConversationLength { get; set; }
        public List<string> MostDiscussedTopics { get; set; } = new();
        public Dictionary<string, int> UserActivityLevels { get; set; } = new();
        public TimeSpan AverageSessionDuration { get; set; }
    }

    public async Task<MemoryStats> AnalyzeMemoryUsage(IMemoryStore memoryStore)
    {
        var allConversations = await memoryStore.GetAllConversationsAsync();
        
        var stats = new MemoryStats
        {
            TotalUsers = allConversations.Keys.Count,
            TotalConversations = allConversations.Count,
            AverageConversationLength = allConversations.Values.Any() ? 
                (int)allConversations.Values.Average(c => c.Count) : 0
        };

        // Analyze topics
        var allMessages = allConversations.Values
            .SelectMany(c => c.Where(m => m.Role == AuthorRole.User))
            .Select(m => m.Content ?? "")
            .ToList();
        
        stats.MostDiscussedTopics = await ExtractTopics(allMessages);
        
        // Analyze user activity
        stats.UserActivityLevels = allConversations.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.Count(m => m.Role == AuthorRole.User)
        );
        
        return stats;
    }

    private async Task<List<string>> ExtractTopics(List<string> messages)
    {
        var combinedMessages = string.Join(" ", messages);
        
        var topicPrompt = $"""
            Analyze these user messages and identify the top 5 most common topics:
            
            {combinedMessages}
            
            Return just the topic names, one per line.
            """;
        
        var topics = await kernel.InvokePromptAsync(topicPrompt);
        return topics.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList();
    }
}
```

---

## 🎯 Memory Strategies for Different Use Cases

### **Strategy 1: Customer Support Bot**
```csharp
public class SupportBotMemory
{
    public class SupportContext
    {
        public string TicketNumber { get; set; } = "";
        public string IssueType { get; set; } = "";
        public List<string> PreviousSolutions { get; set; } = new();
        public string CustomerSentiment { get; set; } = "neutral";
        public int EscalationLevel { get; set; } = 0;
    }

    public async Task<string> ProcessSupportQuery(string userInput, string userId)
    {
        var context = await LoadSupportContext(userId);
        
        // Detect if this is about the same issue
        var isRelatedIssue = await DetectRelatedIssue(userInput, context.IssueType);
        
        if (isRelatedIssue && !string.IsNullOrEmpty(context.TicketNumber))
        {
            // Continue existing support conversation
            return await ContinueSupportConversation(userInput, context);
        }
        else
        {
            // Start new support session
            return await StartNewSupportSession(userInput, userId);
        }
    }
    
    private async Task<string> ContinueSupportConversation(string userInput, SupportContext context)
    {
        var prompt = $"""
            Continuing support for ticket {context.TicketNumber}.
            Issue type: {context.IssueType}
            Previous solutions tried: {string.Join(", ", context.PreviousSolutions)}
            Customer sentiment: {context.CustomerSentiment}
            
            Customer says: {userInput}
            
            Provide helpful guidance and track if escalation is needed.
            """;
        
        return await kernel.InvokePromptAsync(prompt);
    }
}
```

### **Strategy 2: Development Team Bot**
```csharp
public class DevTeamBotMemory
{
    public class DeveloperContext
    {
        public string DeveloperName { get; set; } = "";
        public List<string> CurrentProjects { get; set; } = new();
        public Dictionary<string, string> TechnicalPreferences { get; set; } = new();
        public List<string> RecentQueries { get; set; } = new();
        public string ExpertiseLevel { get; set; } = "intermediate";
    }

    public async Task<string> ProcessDeveloperQuery(string userInput, string userId)
    {
        var devContext = await LoadDeveloperContext(userId);
        
        // Adapt response style based on developer's expertise
        var prompt = BuildPersonalizedPrompt(userInput, devContext);
        
        var response = await kernel.InvokePromptAsync(prompt);
        
        // Learn from this interaction
        await UpdateDeveloperProfile(userId, userInput, response.ToString());
        
        return response.ToString();
    }
    
    private string BuildPersonalizedPrompt(string userInput, DeveloperContext context)
    {
        var promptBuilder = new StringBuilder();
        
        promptBuilder.AppendLine($"You are helping {context.DeveloperName}, a {context.ExpertiseLevel} developer.");
        
        if (context.CurrentProjects.Any())
        {
            promptBuilder.AppendLine($"They work on: {string.Join(", ", context.CurrentProjects)}");
        }
        
        if (context.TechnicalPreferences.Any())
        {
            promptBuilder.AppendLine("Their preferences:");
            foreach (var pref in context.TechnicalPreferences)
            {
                promptBuilder.AppendLine($"  {pref.Key}: {pref.Value}");
            }
        }
        
        promptBuilder.AppendLine($"Current question: {userInput}");
        
        return promptBuilder.ToString();
    }
}
```

---

## 🔄 Memory Synchronization

### **Multi-Session Memory Sync**
```csharp
public class DistributedMemoryManager
{
    private readonly ICacheService _cache;
    private readonly IPersistentStorage _storage;
    
    public async Task<ChatHistory> GetConversationAsync(string userId, string sessionId)
    {
        // Try cache first (fast)
        var cached = await _cache.GetAsync<ChatHistory>($"chat:{userId}");
        if (cached != null)
        {
            return cached;
        }
        
        // Fall back to persistent storage
        var stored = await _storage.LoadConversationAsync(userId);
        if (stored != null)
        {
            // Cache for future requests
            await _cache.SetAsync($"chat:{userId}", stored, TimeSpan.FromMinutes(30));
        }
        
        return stored ?? new ChatHistory();
    }

    public async Task SaveConversationAsync(string userId, ChatHistory conversation)
    {
        // Save to cache immediately (for current session)
        await _cache.SetAsync($"chat:{userId}", conversation, TimeSpan.FromHours(1));
        
        // Save to persistent storage (for future sessions)
        await _storage.SaveConversationAsync(userId, conversation);
    }
    
    public async Task SyncMemoryAcrossSessions(string userId)
    {
        var persistentMemory = await _storage.LoadConversationAsync(userId);
        var cacheMemory = await _cache.GetAsync<ChatHistory>($"chat:{userId}");
        
        if (persistentMemory != null && cacheMemory != null)
        {
            // Merge memories (cache is more recent)
            var merged = MergeConversations(persistentMemory, cacheMemory);
            await SaveConversationAsync(userId, merged);
        }
    }
}
```

---

## 🧪 Memory Testing and Validation

### **Memory Consistency Tests**
```csharp
[TestFixture]
public class MemoryTests
{
    private MemoryManager _memoryManager;
    private TestKernel _testKernel;

    [SetUp]
    public void Setup()
    {
        _memoryManager = new MemoryManager();
        _testKernel = new TestKernel();
    }

    [Test]
    public async Task ConversationMemory_RemembersContext()
    {
        var userId = "test-user";
        var bot = new ChatBot(_testKernel, _memoryManager);

        // First interaction
        var response1 = await bot.ProcessMessageAsync("I'm working on the PaymentService project", userId);
        
        // Second interaction should remember project context
        var response2 = await bot.ProcessMessageAsync("How many bugs are in my project?", userId);
        
        Assert.IsTrue(response2.Contains("PaymentService") || 
                     response2.Contains("payment", StringComparison.OrdinalIgnoreCase),
            "Bot should remember the project context");
    }

    [Test]
    public async Task MemoryPersistence_SurvivesRestart()
    {
        var userId = "persistence-test";
        
        // Save conversation
        var originalHistory = new ChatHistory();
        originalHistory.AddUserMessage("Remember that I prefer detailed technical explanations");
        await _memoryManager.SaveConversationAsync(userId, originalHistory);
        
        // Simulate application restart
        var newMemoryManager = new MemoryManager();
        
        // Load conversation
        var loadedHistory = await newMemoryManager.LoadConversationAsync(userId);
        
        Assert.IsNotNull(loadedHistory);
        Assert.IsTrue(loadedHistory.Any(m => m.Content.Contains("detailed technical")));
    }

    [Test]
    public async Task MemoryOptimization_HandlesLongConversations()
    {
        var longHistory = new ChatHistory();
        
        // Create a very long conversation (100 messages)
        for (int i = 0; i < 50; i++)
        {
            longHistory.AddUserMessage($"Question {i}: Tell me about topic {i}");
            longHistory.AddAssistantMessage($"Answer {i}: Here's information about topic {i}...");
        }
        
        var optimized = await _memoryManager.OptimizeMemoryAsync(longHistory);
        
        Assert.IsTrue(optimized.Count < longHistory.Count, "Memory should be compressed");
        Assert.IsTrue(optimized.Count > 10, "Should keep reasonable amount of context");
    }
}
```

---

## 🎯 Memory Best Practices

### **✅ Do This**
- **Store user preferences** and adapt responses accordingly
- **Compress old conversations** to manage token limits
- **Use appropriate storage** for your scale (files for small apps, database for large)
- **Test memory persistence** to ensure reliability
- **Clean up old data** to prevent storage bloat
- **Monitor memory performance** and optimize as needed

### **❌ Avoid This**
- **Storing sensitive information** in conversation memory
- **Unlimited memory growth** without cleanup strategies
- **Ignoring token limits** when building conversation context
- **Mixing user data** between different conversations
- **Storing raw API responses** instead of processed information

### **Security Considerations**
```csharp
public class SecureMemoryManager
{
    public async Task SaveConversationAsync(string userId, ChatHistory conversation)
    {
        // Sanitize conversation before saving
        var sanitized = SanitizeConversation(conversation);
        await _storage.SaveAsync(userId, sanitized);
    }
    
    private ChatHistory SanitizeConversation(ChatHistory conversation)
    {
        var sanitized = new ChatHistory();
        
        foreach (var message in conversation)
        {
            var content = message.Content ?? "";
            
            // Remove sensitive patterns
            content = Regex.Replace(content, @"password\s*[:=]\s*\w+", "[REDACTED]", RegexOptions.IgnoreCase);
            content = Regex.Replace(content, @"api[_-]?key\s*[:=]\s*[\w-]+", "[REDACTED]", RegexOptions.IgnoreCase);
            content = Regex.Replace(content, @"\b\d{4}[-\s]?\d{4}[-\s]?\d{4}[-\s]?\d{4}\b", "[REDACTED]", RegexOptions.IgnoreCase);
            
            sanitized.Add(new ChatMessageContent(message.Role, content));
        }
        
        return sanitized;
    }
}
```

---

## 🚀 Advanced Memory Patterns

### **Contextual Memory Injection**
```csharp
public class ContextualMemoryService
{
    public async Task<string> ProcessWithContext(string userInput, string userId)
    {
        // Load user's memory profile
        var profile = await LoadUserProfile(userId);
        
        // Inject relevant context based on current query
        var relevantContext = ExtractRelevantContext(userInput, profile);
        
        var contextualPrompt = $"""
            User profile context: {relevantContext}
            Current request: {userInput}
            
            Use the context to provide a personalized, helpful response.
            """;
        
        return await kernel.InvokePromptAsync(contextualPrompt);
    }
    
    private string ExtractRelevantContext(string userInput, UserProfile profile)
    {
        var contextBuilder = new StringBuilder();
        
        // Add relevant project context
        if (userInput.ToLower().Contains("bug") && profile.PreferredProjects.Any())
        {
            contextBuilder.AppendLine($"User typically works on: {string.Join(", ", profile.PreferredProjects)}");
        }
        
        // Add expertise context
        if (profile.ExpertiseAreas.Any(area => userInput.ToLower().Contains(area.ToLower())))
        {
            contextBuilder.AppendLine($"User has expertise in: {string.Join(", ", profile.ExpertiseAreas)}");
        }
        
        return contextBuilder.ToString();
    }
}
```

---

## 📊 Memory Performance Optimization

### **Efficient Memory Retrieval**
```csharp
public class OptimizedMemoryStore
{
    private readonly LRUCache<string, ChatHistory> _memoryCache;
    private readonly ILogger<OptimizedMemoryStore> _logger;

    public OptimizedMemoryStore(int cacheSize = 100)
    {
        _memoryCache = new LRUCache<string, ChatHistory>(cacheSize);
    }

    public async Task<ChatHistory?> GetConversationAsync(string userId)
    {
        // Check memory cache first
        if (_memoryCache.TryGetValue(userId, out var cached))
        {
            _logger.LogDebug("Retrieved conversation from memory cache for {UserId}", userId);
            return cached;
        }
        
        // Load from persistent storage
        var conversation = await LoadFromStorage(userId);
        if (conversation != null)
        {
            _memoryCache.Add(userId, conversation);
            _logger.LogDebug("Loaded conversation from storage for {UserId}", userId);
        }
        
        return conversation;
    }

    public async Task SaveConversationAsync(string userId, ChatHistory conversation)
    {
        // Update cache immediately
        _memoryCache.AddOrUpdate(userId, conversation);
        
        // Save to storage asynchronously
        _ = Task.Run(async () => 
        {
            try
            {
                await SaveToStorage(userId, conversation);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save conversation to storage for {UserId}", userId);
            }
        });
    }
}

public class LRUCache<TKey, TValue>
{
    private readonly int _maxSize;
    private readonly Dictionary<TKey, LinkedListNode<(TKey Key, TValue Value)>> _cache;
    private readonly LinkedList<(TKey Key, TValue Value)> _lruList;

    public LRUCache(int maxSize)
    {
        _maxSize = maxSize;
        _cache = new Dictionary<TKey, LinkedListNode<(TKey, TValue)>>();
        _lruList = new LinkedList<(TKey, TValue)>();
    }

    public bool TryGetValue(TKey key, out TValue value)
    {
        if (_cache.TryGetValue(key, out var node))
        {
            // Move to front (most recently used)
            _lruList.Remove(node);
            _lruList.AddFirst(node);
            value = node.Value.Value;
            return true;
        }
        
        value = default!;
        return false;
    }

    public void AddOrUpdate(TKey key, TValue value)
    {
        if (_cache.TryGetValue(key, out var existingNode))
        {
            // Update existing
            _lruList.Remove(existingNode);
            existingNode.Value = (key, value);
            _lruList.AddFirst(existingNode);
        }
        else
        {
            // Add new
            if (_cache.Count >= _maxSize)
            {
                // Remove least recently used
                var lru = _lruList.Last!;
                _lruList.RemoveLast();
                _cache.Remove(lru.Value.Key);
            }
            
            var newNode = _lruList.AddFirst((key, value));
            _cache[key] = newNode;
        }
    }
}
```

---

## 🏁 Summary and Next Steps

### **What You've Learned**
- ✅ **Memory Types**: Short-term, session, and long-term memory strategies
- ✅ **Implementation**: File-based and database storage options
- ✅ **Optimization**: Token management and conversation compression
- ✅ **Personalization**: User profiles and contextual memory injection
- ✅ **Maintenance**: Cleanup strategies and performance monitoring

### **Key Takeaways**
- **Memory makes ChatBots feel intelligent** by maintaining context
- **Different storage strategies** serve different needs and scales
- **Token limits require active management** in long conversations
- **User personalization improves experience** significantly
- **Memory requires maintenance** to prevent bloat and ensure performance

### **Ready for Production**
You now understand how to:
- Implement conversation memory that scales
- Manage token limits effectively
- Personalize user experiences
- Maintain memory systems in production
- Test memory functionality thoroughly

### **Next Steps**
Continue your learning journey:
1. **[Best Practices](./best-practices.md)** - Professional development patterns
2. **[Exercises](./exercises.md)** - Hands-on practice with memory
3. **[Level 3: DevOps Integration](../03-devops-integration/)** - Connect to Azure DevOps

---

**🎉 You've mastered conversation memory! Your ChatBot will now feel intelligent and personalized.**

**Next Step**: [Best Practices](./best-practices.md) →
