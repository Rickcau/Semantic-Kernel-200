# 💬 Understanding Prompts and Completions

Prompts and completions are the fundamental communication mechanism between your application and AI models. Understanding how to craft effective prompts is essential for building great AI experiences.

## 🎯 Learning Objectives

By the end of this section, you will:
- ✅ Understand what prompts and completions are
- ✅ Know the different types of messages in conversations
- ✅ Master prompt engineering techniques
- ✅ Implement effective prompt patterns in Semantic Kernel
- ✅ Optimize AI responses through better prompting
- ✅ Handle common prompting challenges

## ⏱️ Time Investment
**Estimated Time**: 60-75 minutes

---

## 🤖 What Are Prompts and Completions?

### **Simple Definitions**
- **Prompt**: The input you send to an AI model (your question or instruction)
- **Completion**: The response the AI model sends back (its answer)

### **The Communication Cycle**
```
Your App → [Prompt] → AI Model → [Completion] → Your App
```

### **Real Example**
```csharp
// Prompt (what you send)
string prompt = "Explain what a bug is in software development";

// Semantic Kernel processes this
var response = await kernel.InvokePromptAsync(prompt);

// Completion (what AI returns)
Console.WriteLine(response);
// Output: "A bug in software development is an error, flaw, or fault..."
```

---

## 📨 Types of Messages

### **System Messages**
Set the AI's role and behavior for the entire conversation.

```csharp
string systemPrompt = """
You are a helpful DevOps assistant specializing in Azure DevOps and bug tracking. 
You should:
- Be concise and professional
- Focus on practical solutions
- Ask clarifying questions when needed
- Use technical terms appropriately
""";
```

**When to Use**: 
- Define the AI's personality and expertise
- Set conversation guidelines and constraints
- Establish response format preferences

### **User Messages** 
The actual questions or requests from users.

```csharp
string userMessage = "How do I create a new work item in Azure DevOps?";
```

**When to Use**:
- User's actual questions or commands
- Follow-up questions in conversations
- Providing additional context or corrections

### **Assistant Messages**
Previous AI responses (for conversation context).

```csharp
// Building conversation history
var chatHistory = new ChatHistory();
chatHistory.AddSystemMessage(systemPrompt);
chatHistory.AddUserMessage("What is a sprint in Agile?");
chatHistory.AddAssistantMessage("A sprint is a time-boxed iteration...");
chatHistory.AddUserMessage("How long should a sprint be?"); // AI knows context
```

**When to Use**:
- Maintaining conversation continuity
- Providing context for follow-up questions
- Building on previous responses

---

## 🎨 Prompt Engineering Fundamentals

### **The CLEAR Framework**

#### **C - Context**
Provide relevant background information.
```csharp
// ❌ Vague
"Fix the bug"

// ✅ Clear Context
"""
You are helping a junior developer troubleshoot a bug in an ASP.NET Core application. 
The application is throwing a NullReferenceException in the user controller.
"""
```

#### **L - Length**
Be appropriately detailed - not too short, not too long.
```csharp
// ❌ Too Short
"Summarize"

// ❌ Too Long  
"Please provide a comprehensive detailed summary with extensive background..."

// ✅ Right Length
"Summarize the key points from this bug report in 2-3 sentences"
```

#### **E - Examples**
Show what you want with concrete examples.
```csharp
string promptWithExamples = """
Format bug summaries like this:
Example: "Bug #1234: Login page crashes on mobile devices (P1, assigned to Sarah)"

Now format this bug: [bug details here]
""";
```

#### **A - Action**
Use clear, actionable verbs.
```csharp
// ❌ Passive
"Information about deployment status would be good"

// ✅ Active
"Check the deployment status and report any failures"
```

#### **R - Role**
Define who the AI should act as.
```csharp
"""
You are an experienced DevOps engineer helping a development team.
Analyze this build failure and suggest specific solutions.
"""
```

---

## 🔧 Prompt Patterns for ChatBots

### **1. Instruction Pattern**
Direct commands for specific tasks.

```csharp
public async Task<string> GetBugSummaryAsync(string bugId)
{
    string prompt = $"""
    You are a DevOps assistant. Analyze bug #{bugId} and provide a summary including:
    1. Bug title and description  
    2. Priority and severity
    3. Current assignee and status
    4. Recent activity or comments
    
    Use the GetBugDetails function to retrieve the information.
    """;
    
    return await kernel.InvokePromptAsync(prompt);
}
```

### **2. Few-Shot Learning Pattern**
Provide examples to guide AI behavior.

```csharp
string fewShotPrompt = """
You help developers understand work item status. Format responses like these examples:

User: "What's the status of bug 1234?"
Assistant: "Bug 1234 (Login validation error) is currently In Progress, assigned to Mike Smith. Last updated 2 days ago."

User: "How many P1 bugs are open?"  
Assistant: "There are currently 3 P1 bugs open: Bug 1234 (Mike), Bug 5678 (Sarah), Bug 9012 (unassigned)."

Now respond to: {{$userQuestion}}
""";
```

### **3. Chain-of-Thought Pattern**
Guide AI through step-by-step reasoning.

```csharp
string chainOfThoughtPrompt = """
To help with this deployment issue, I need to think through this step-by-step:

1. First, check the current build status
2. Then, identify any failing tests
3. Next, review recent code changes
4. Finally, determine if this blocks deployment

Let me start by checking the build status...
""";
```

### **4. Conversation Continuation Pattern**
Reference previous context naturally.

```csharp
string continuationPrompt = """
Based on our previous conversation about the payment system bugs, 
and considering the new information you've provided about the timeout errors,
let me update my analysis...
""";
```

---

## 🛠️ Implementing Prompts in Semantic Kernel

### **Basic Prompt Execution**
```csharp
// Simple string prompt
var response = await kernel.InvokePromptAsync("Explain what CI/CD means");

// Prompt with variables
var promptTemplate = "Explain {{$concept}} in the context of {{$domain}}";
var arguments = new KernelArguments
{
    ["concept"] = "continuous integration",
    ["domain"] = "software development"
};
var response = await kernel.InvokePromptAsync(promptTemplate, arguments);
```

### **System Message with User Input**
```csharp
public class ChatBotService
{
    private readonly Kernel _kernel;
    private readonly ChatHistory _chatHistory;

    public ChatBotService(Kernel kernel)
    {
        _kernel = kernel;
        _chatHistory = new ChatHistory();
        
        // Set system behavior once
        _chatHistory.AddSystemMessage("""
            You are a helpful DevOps assistant. You can help with:
            - Azure DevOps work items and queries
            - Build and deployment issues  
            - General software development questions
            
            Always be concise, professional, and ask for clarification when needed.
            """);
    }

    public async Task<string> GetResponseAsync(string userInput)
    {
        // Add user message
        _chatHistory.AddUserMessage(userInput);
        
        // Get AI response
        var response = await _kernel.GetRequiredService<IChatCompletionService>()
            .GetChatMessageContentAsync(_chatHistory);
        
        // Add AI response to history
        _chatHistory.AddAssistantMessage(response.Content);
        
        return response.Content;
    }
}
```

### **Prompt with Function Calling**
```csharp
[KernelFunction]
[Description("Get details about a specific work item")]
public async Task<string> GetWorkItemDetails(
    [Description("The work item ID")] int workItemId)
{
    // Your Azure DevOps API logic here
    return $"Work item {workItemId}: Login bug - High priority, assigned to Sarah";
}

// Prompt that can use the function
string functionPrompt = """
I'm a DevOps assistant that can look up work item details.
If someone asks about a specific work item (by number), I'll use the GetWorkItemDetails function.

User question: {{$userInput}}
""";
```

---

## 🎯 Advanced Prompt Techniques

### **Temperature and Response Control**
```csharp
var promptExecutionSettings = new OpenAIPromptExecutionSettings
{
    Temperature = 0.1f,        // Lower = more consistent, deterministic
    MaxTokens = 200,          // Limit response length
    TopP = 0.9f,              // Focus on most likely tokens
    FrequencyPenalty = 0.1f,  // Reduce repetition
    PresencePenalty = 0.1f    // Encourage topic diversity
};

var response = await kernel.InvokePromptAsync(prompt, 
    new KernelArguments(promptExecutionSettings));
```

**Temperature Guide**:
- **0.0 - 0.3**: Consistent, factual responses (good for data queries)
- **0.4 - 0.7**: Balanced creativity and consistency (good for general chat)
- **0.8 - 1.0**: Creative, varied responses (good for brainstorming)

### **Prompt Chaining**
Break complex tasks into multiple prompts.

```csharp
public async Task<string> AnalyzeDeploymentIssue(string issue)
{
    // Step 1: Understand the issue
    var analysis = await kernel.InvokePromptAsync($"""
        Analyze this deployment issue and identify the key components involved:
        {issue}
        
        Focus on: technology stack, error types, affected systems.
        """);

    // Step 2: Generate solutions based on analysis
    var solutions = await kernel.InvokePromptAsync($"""
        Based on this analysis of a deployment issue:
        {analysis}
        
        Provide 3 specific, actionable solutions ranked by likelihood of success.
        """);

    return solutions.ToString();
}
```

### **Dynamic Prompt Construction**
Build prompts based on context and user history.

```csharp
public class ContextualPromptBuilder
{
    public string BuildPrompt(string userInput, List<string> recentTopics, string userExperience)
    {
        var promptBuilder = new StringBuilder();
        
        // Adjust tone based on experience level
        if (userExperience == "beginner")
        {
            promptBuilder.AppendLine("Explain in simple terms with examples.");
        }
        else if (userExperience == "expert")
        {
            promptBuilder.AppendLine("Provide technical details and assume deep knowledge.");
        }
        
        // Add context from recent conversation
        if (recentTopics.Any())
        {
            promptBuilder.AppendLine($"Recent topics we discussed: {string.Join(", ", recentTopics)}");
        }
        
        promptBuilder.AppendLine($"User question: {userInput}");
        
        return promptBuilder.ToString();
    }
}
```

---

## 🚨 Common Prompting Pitfalls

### **1. Vague Instructions**
```csharp
// ❌ Too Vague
"Help with the bug"

// ✅ Specific
"Analyze bug #1234 and explain why it's marked as P1 priority, including the business impact"
```

### **2. Conflicting Instructions**
```csharp
// ❌ Contradictory
"""
Be very brief and concise. 
Also provide detailed explanations with examples and background context.
"""

// ✅ Clear Priority
"""
Provide a brief summary first, then include detailed technical analysis if requested.
"""
```

### **3. Overloading Context**
```csharp
// ❌ Too Much Context
"""
You are a DevOps expert and also a project manager and also a developer 
and also a tester and also a security specialist and also...
"""

// ✅ Focused Role
"""
You are a DevOps specialist focused on Azure DevOps work item management 
and build/deployment processes.
"""
```

### **4. Assuming AI Knowledge**
```csharp
// ❌ Assumes AI Knows Current State
"Update the bug we discussed"

// ✅ Provides Context
"Update bug #1234 (the login validation issue we analyzed earlier) with the test results"
```

---

## 🧪 Testing and Optimizing Prompts

### **A/B Testing Prompts**
```csharp
public async Task<(string ResponseA, string ResponseB)> TestPrompts(string userInput)
{
    string promptA = $"As a DevOps expert, {userInput}";
    string promptB = $"You are a helpful DevOps assistant. Question: {userInput}";
    
    var responseA = await kernel.InvokePromptAsync(promptA);
    var responseB = await kernel.InvokePromptAsync(promptB);
    
    return (responseA.ToString(), responseB.ToString());
}
```

### **Measuring Prompt Effectiveness**
```csharp
public class PromptAnalyzer
{
    public async Task<PromptMetrics> AnalyzePrompt(string prompt)
    {
        var stopwatch = Stopwatch.StartNew();
        var response = await kernel.InvokePromptAsync(prompt);
        stopwatch.Stop();
        
        return new PromptMetrics
        {
            ResponseTime = stopwatch.ElapsedMilliseconds,
            TokensUsed = CountTokens(prompt + response),
            ResponseLength = response.ToString().Length,
            ContainsRequestedInfo = ValidateResponse(response.ToString())
        };
    }
}
```

### **Iterative Prompt Improvement**
```csharp
public async Task<string> OptimizePrompt(string basePrompt, string expectedResponse)
{
    var attempts = new List<string>
    {
        basePrompt,
        $"Please {basePrompt}",
        $"{basePrompt} Be specific and provide examples.",
        $"You are an expert. {basePrompt} Format your response clearly."
    };
    
    foreach (var attempt in attempts)
    {
        var response = await kernel.InvokePromptAsync(attempt);
        var similarity = CalculateSimilarity(response.ToString(), expectedResponse);
        
        if (similarity > 0.8) // 80% similarity threshold
        {
            return attempt;
        }
    }
    
    return basePrompt; // Fallback to original
}
```

---

## 💡 Prompt Templates and Reusable Patterns

### **Template for Bug Analysis**
```csharp
string bugAnalysisTemplate = """
You are analyzing bug report #{bugId}.

Context: {context}
Priority: {priority} 
Reporter: {reporter}

Please provide:
1. Root cause analysis
2. Impact assessment  
3. Recommended next steps
4. Similar issues (if any)

Format as a professional bug analysis report.
""";
```

### **Template for User Assistance**
```csharp
string userHelpTemplate = """
A {userRole} needs help with: {userQuestion}

Their experience level: {experienceLevel}
Previous context: {conversationHistory}

Respond in a way that:
- Matches their technical level
- References previous discussion if relevant
- Provides actionable guidance
- Asks clarifying questions if needed
""";
```

### **Template for Data Queries**
```csharp
string dataQueryTemplate = """
The user wants to know: {userQuery}

Available data sources:
- Azure DevOps work items
- ServiceNow incidents
- Build/deployment logs

Steps:
1. Determine which data source(s) to query
2. Use appropriate functions to get data
3. Format results in a user-friendly way
4. Highlight key insights or patterns

Query: {userQuery}
""";
```

---

## 🎯 Practical Examples

### **Example 1: Bug Status Inquiry**
```csharp
public async Task<string> HandleBugStatusQuestion(string bugId, string context = "")
{
    string prompt = $"""
    You are a DevOps assistant helping a team member check bug status.
    
    Request: Get status of bug #{bugId}
    {(string.IsNullOrEmpty(context) ? "" : $"Additional context: {context}")}
    
    Use the GetBugDetails function to retrieve current information, then format a response that includes:
    - Current status and priority
    - Who it's assigned to
    - When it was last updated
    - Any blocking issues or dependencies
    
    Keep the response conversational and helpful.
    """;
    
    return await kernel.InvokePromptAsync(prompt);
}
```

### **Example 2: Deployment Assistance**
```csharp
public async Task<string> HandleDeploymentQuestion(string userQuestion)
{
    string prompt = $"""
    You are a DevOps specialist helping with deployment-related questions.
    
    User question: {userQuestion}
    
    If this is about:
    - Build failures: Use GetBuildStatus function
    - Deployment status: Use GetDeploymentInfo function  
    - Release planning: Provide general guidance
    - Environment issues: Ask for specific details
    
    Always provide actionable next steps and offer to help further.
    """;
    
    return await kernel.InvokePromptAsync(prompt);
}
```

### **Example 3: Learning and Guidance**
```csharp
public async Task<string> HandleLearningQuestion(string topic, string userLevel)
{
    string prompt = $"""
    You are a patient teacher helping someone learn DevOps concepts.
    
    Topic: {topic}
    User experience level: {userLevel}
    
    Guidelines:
    - For beginners: Use simple language, provide analogies, give step-by-step instructions
    - For intermediate: Include technical details but explain complex concepts
    - For experts: Focus on advanced patterns, edge cases, and best practices
    
    Provide a clear explanation and offer to elaborate on any part they find confusing.
    """;
    
    return await kernel.InvokePromptAsync(prompt);
}
```

---

## 🔍 Debugging and Troubleshooting Prompts

### **Common Response Issues**

#### **Issue: AI Doesn't Call Functions**
```csharp
// ❌ Problem: Vague instruction
"Help me with bugs"

// ✅ Solution: Explicit function guidance
"""
I need help with bug information. Please use the GetBugDetails function 
to look up specific bugs, or GetBugCount function for summaries.
"""
```

#### **Issue: Inconsistent Response Format**
```csharp
// ❌ Problem: No format specification
"List the bugs"

// ✅ Solution: Specify exact format
"""
List bugs in this format:
- Bug #ID: Title (Priority, Assignee)

Example: Bug #1234: Login fails on mobile (P1, Sarah)
"""
```

#### **Issue: AI Hallucinates Information**
```csharp
// ❌ Problem: Asking for unknown data
"What bugs were created today?"

// ✅ Solution: Instruct to use functions only
"""
Check for bugs created today by using the GetRecentBugs function.
If the function returns no data, say "No recent bugs found" - don't guess.
"""
```

### **Prompt Testing and Validation**
```csharp
public class PromptTester
{
    public class TestCase
    {
        public string Input { get; set; } = "";
        public string ExpectedPattern { get; set; } = "";
        public bool ShouldCallFunction { get; set; }
        public string ExpectedFunction { get; set; } = "";
    }

    public async Task<bool> ValidatePrompt(string prompt, List<TestCase> testCases)
    {
        var allPassed = true;
        
        foreach (var test in testCases)
        {
            var response = await kernel.InvokePromptAsync($"{prompt}\n\nUser: {test.Input}");
            var responseText = response.ToString();
            
            // Check pattern match
            if (!string.IsNullOrEmpty(test.ExpectedPattern))
            {
                var regex = new Regex(test.ExpectedPattern, RegexOptions.IgnoreCase);
                if (!regex.IsMatch(responseText))
                {
                    Console.WriteLine($"❌ Test failed: Expected pattern '{test.ExpectedPattern}' not found");
                    allPassed = false;
                }
            }
            
            // Check function calling
            if (test.ShouldCallFunction && !responseText.Contains(test.ExpectedFunction))
            {
                Console.WriteLine($"❌ Test failed: Expected function '{test.ExpectedFunction}' not called");
                allPassed = false;
            }
        }
        
        return allPassed;
    }
}
```

---

## ⚡ Performance Optimization

### **Efficient Prompt Design**
```csharp
// ❌ Inefficient: Long, repetitive prompts
string inefficientPrompt = """
You are a DevOps assistant. You help with bugs. You help with deployments. 
You help with work items. You help with Azure DevOps. You can query databases...
[500 more words of instructions]
""";

// ✅ Efficient: Concise, clear prompts
string efficientPrompt = """
DevOps Assistant: Help with Azure DevOps and ServiceNow queries.
Use available functions for real data. Be concise and professional.
""";
```

### **Token Usage Monitoring**
```csharp
public class TokenUsageTracker
{
    private readonly Dictionary<string, int> _tokenUsage = new();

    public void TrackTokens(string promptType, int promptTokens, int completionTokens)
    {
        var total = promptTokens + completionTokens;
        
        if (!_tokenUsage.ContainsKey(promptType))
            _tokenUsage[promptType] = 0;
            
        _tokenUsage[promptType] += total;
    }

    public Dictionary<string, decimal> GetCostAnalysis(decimal costPerToken = 0.00003m) // GPT-4 pricing
    {
        return _tokenUsage.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value * costPerToken
        );
    }

    public void LogUsageStats()
    {
        Console.WriteLine("📊 Token Usage Statistics:");
        foreach (var usage in _tokenUsage)
        {
            Console.WriteLine($"  {usage.Key}: {usage.Value:N0} tokens");
        }
    }
}
```

---

## 🎯 ChatBot-Specific Prompt Patterns

### **Greeting and Onboarding**
```csharp
string greetingPrompt = """
Welcome! I'm your DevOps assistant. I can help you with:

🔧 Azure DevOps: Check work items, build status, sprint progress
🎫 ServiceNow: View incidents, create tickets, check service status  
💡 General Help: DevOps best practices, troubleshooting guidance

What would you like to know? You can ask things like:
- "How many P1 bugs are open?"
- "What incidents are assigned to me?"
- "Explain continuous integration"
""";
```

### **Error Recovery**
```csharp
public async Task<string> HandleError(string originalInput, Exception error)
{
    string errorRecoveryPrompt = $"""
    The user asked: "{originalInput}"
    
    We encountered an error: {error.Message}
    
    Please:
    1. Apologize briefly without technical details
    2. Suggest what the user can try instead
    3. Offer alternative ways to get the information
    4. Ask if they'd like help with something else
    
    Keep it helpful and positive.
    """;
    
    return await kernel.InvokePromptAsync(errorRecoveryPrompt);
}
```

### **Clarification and Follow-up**
```csharp
string clarificationPrompt = """
The user's request is ambiguous: "{userInput}"

This could mean:
- Option A: [specific interpretation]
- Option B: [alternative interpretation]

Ask a clarifying question to understand exactly what they need.
Phrase it naturally like: "Are you looking for... or do you mean...?"
""";
```

---

## 📚 Best Practices Summary

### **✅ Do This**
- **Start with system messages** to establish AI behavior
- **Use clear, specific instructions** instead of vague requests
- **Provide examples** of desired output format
- **Include error handling** for when functions fail
- **Test prompts thoroughly** with various inputs
- **Monitor token usage** to control costs
- **Keep conversation context** for natural dialogue

### **❌ Avoid This**
- **Overly complex prompts** that confuse the AI
- **Contradictory instructions** that lead to inconsistent behavior
- **Assuming AI knowledge** about your specific systems
- **Ignoring error cases** in prompt design
- **Hard-coding responses** instead of letting AI generate them
- **Exposing technical errors** to end users

---

## 🎓 Knowledge Check

### **Quick Quiz**
1. What's the difference between a prompt and a completion?
2. When should you use system messages vs user messages?
3. How do you make AI responses more consistent?
4. What's the best way to handle errors in prompts?

### **Practical Exercise**
Create a prompt that:
- Asks the AI to analyze a deployment failure
- Uses the user's experience level to adjust explanation depth
- Includes error handling instructions
- Specifies a clear output format

---

## 🚀 Next Steps

### **What You've Learned**
- ✅ Prompts are instructions; completions are responses
- ✅ Different message types serve different purposes
- ✅ Good prompts are clear, specific, and include examples
- ✅ Semantic Kernel makes prompt management easier
- ✅ Testing and optimization improve AI performance

### **Ready for Advanced Topics**
Now you can move on to:
1. **[Conversation Memory](./conversations-memory.md)** - Making AI remember context
2. **[Best Practices](./best-practices.md)** - Professional development patterns
3. **[Exercises](./exercises.md)** - Hands-on practice

### **Pro Tips to Remember**
- **Iterate on prompts** - your first version won't be perfect
- **Use conversation history** to maintain context
- **Monitor costs** - tokens add up quickly
- **Plan for errors** - systems fail, prompts should handle it gracefully

---

**🎉 You now understand how to communicate effectively with AI models!**

**Next Step**: [Conversation Memory](./conversations-memory.md) →
