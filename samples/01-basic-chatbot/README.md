# 🤖 Sample 01: Basic ChatBot

This is the first sample in our GenAI ChatBot learning series. It demonstrates the fundamental concepts of building a conversational AI application using Microsoft Semantic Kernel and Azure OpenAI.

## 🎯 What You'll Learn

- **Semantic Kernel Basics**: How to create and configure a kernel
- **Azure OpenAI Integration**: Connecting to Azure OpenAI service
- **Configuration Management**: Using appsettings.json and user secrets
- **Chat Loop Implementation**: Creating an interactive console chat experience
- **Top-Down Programming**: Organizing code with clear, readable structure

## 🏗️ What This Sample Does

This sample creates a basic conversational AI chatbot that can:
- Answer general questions using Azure OpenAI's GPT models
- Maintain a simple conversation loop in the console
- Handle errors gracefully with user-friendly messages
- Demonstrate the foundation for more advanced AI applications

## 📁 Project Structure

```
01-basic-chatbot/
├── Program.cs              # Main application with top-down design
├── BasicChatBot.csproj     # Project file with dependencies
├── appsettings.json        # Application configuration
├── .env.example            # Configuration template
└── README.md              # This documentation
```

## 🛠️ Prerequisites

Before running this sample, ensure you have:

- ✅ **.NET 8.0 SDK** or higher installed
- ✅ **Azure OpenAI** service instance with a deployed model
- ✅ **API key and endpoint** for your Azure OpenAI service

## 🚀 Quick Start

### 1. Configure Your API Settings

#### Option A: Using appsettings.json
Edit `appsettings.json` and add your Azure OpenAI details:
```json
{
  "AzureOpenAI": {
    "DeploymentName": "gpt-4",
    "Endpoint": "https://your-instance.openai.azure.com/",
    "ApiKey": "your-api-key-here"
  }
}
```

#### Option B: Using User Secrets (Recommended for security)
```bash
# Set user secrets (keeps credentials out of source code)
dotnet user-secrets set "AzureOpenAI:Endpoint" "https://your-instance.openai.azure.com/"
dotnet user-secrets set "AzureOpenAI:ApiKey" "your-api-key-here"
dotnet user-secrets set "AzureOpenAI:DeploymentName" "gpt-4"
```

### 2. Install Dependencies & Run
```bash
# Restore packages
dotnet restore

# Build the project
dotnet build

# Run the chatbot
dotnet run
```

### 3. Start Chatting!
Once running, you can interact with the bot:

```
🤖 Basic ChatBot - Sample 01
==============================

Welcome to the Basic ChatBot!
This is a simple AI assistant powered by Semantic Kernel and Azure OpenAI.

Try asking questions like:
• 'What can you help me with?'
• 'Tell me about AI'
• 'How do chatbots work?'

Type 'exit' to quit.

You: Hello! What can you help me with?
Bot: Hello! I'm a helpful AI assistant built with Microsoft Semantic Kernel...
```

## 🧠 Key Concepts Explained

### Top-Down Programming Style
This sample demonstrates a clear, readable code structure:

```csharp
static async Task Main(string[] args)
{
    // 1. Load configuration
    var configuration = LoadConfiguration();
    
    // 2. Create kernel  
    var kernel = CreateKernel(configuration);
    
    // 3. Start chat
    await StartChatAsync(kernel);
}
```

Each step is broken into focused methods that handle specific responsibilities.

### Semantic Kernel Architecture
The sample shows three key Semantic Kernel concepts:

1. **Kernel Creation**: Central orchestrator for AI services
2. **Service Registration**: Configuring Azure OpenAI as the chat completion service
3. **Prompt Execution**: Sending prompts and receiving responses

### Configuration Management
Demonstrates secure configuration practices:
- **appsettings.json**: Public configuration settings
- **User Secrets**: Sensitive credentials (API keys)
- **Environment Variables**: Deployment-specific overrides

## 🔍 Code Walkthrough

### 1. Main Method Flow
```csharp
static async Task Main(string[] args)
```
- Entry point using top-down design
- Orchestrates configuration loading, kernel creation, and chat startup

### 2. Configuration Loading
```csharp
static IConfiguration LoadConfiguration()
```
- Loads settings from multiple sources in priority order
- Supports appsettings.json, user secrets, and environment variables

### 3. Kernel Creation
```csharp
static Kernel CreateKernel(IConfiguration configuration)
```
- Creates Semantic Kernel instance
- Configures Azure OpenAI chat completion service
- Sets up logging for debugging

### 4. Chat Loop
```csharp
static async Task StartChatAsync(Kernel kernel)
```
- Implements interactive conversation loop
- Handles user input and AI responses
- Includes error handling and user experience features

## 🐛 Troubleshooting

### Common Issues

**"Azure OpenAI configuration missing!"**
- Solution: Check that `AzureOpenAI:Endpoint` and `AzureOpenAI:ApiKey` are configured

**"Unauthorized" or 401 errors**
- Solution: Verify your API key is correct and has proper permissions

**"Model deployment not found"**
- Solution: Check that your `DeploymentName` matches your Azure OpenAI model deployment

**Network timeouts**
- Solution: Check your internet connection and Azure OpenAI service status

## 🎓 Learning Exercises

Try these exercises to deepen your understanding:

1. **Modify the System Prompt**: Change the bot's personality or expertise area
2. **Add Conversation Memory**: Store previous messages in a list
3. **Implement Response Streaming**: Show responses as they're generated
4. **Add Input Validation**: Handle empty inputs or very long messages
5. **Create Custom Responses**: Add special handling for specific keywords

## 🔗 Next Steps

After mastering this basic chatbot:

- **Sample 02**: [DevOps Integration](../02-devops-integration/) - Add Azure DevOps querying capabilities
- **Sample 03**: [ServiceNow Integration](../03-servicenow-integration/) - Connect to ServiceNow for incident management  
- **Sample 04**: [Multi-Agent System](../04-multi-agent-system/) - Orchestrate multiple specialized AI agents

## 📚 Additional Resources

- [Microsoft Semantic Kernel Documentation](https://learn.microsoft.com/en-us/semantic-kernel/)
- [Azure OpenAI Service Documentation](https://learn.microsoft.com/en-us/azure/ai-services/openai/)
- [.NET Configuration Documentation](https://learn.microsoft.com/en-us/dotnet/core/extensions/configuration)

---
**💡 Pro Tip**: This basic structure serves as the foundation for all advanced samples. Understanding these fundamentals will make the subsequent samples much easier to follow!