# 🔧 Sample 02: DevOps Integration ChatBot

This is the second sample in our GenAI ChatBot learning series. It builds upon the basic chatbot from Sample 01 by adding Azure DevOps integration through a custom Semantic Kernel plugin.

## 🎯 What You'll Learn

- **Plugin Development**: How to create custom Semantic Kernel plugins
- **Azure DevOps API Integration**: Connecting to Azure DevOps services
- **Function Calling**: How AI uses functions to query real data
- **WIQL Queries**: Writing Work Item Query Language queries
- **Error Handling**: Robust error handling in plugin functions
- **Configuration Expansion**: Managing multiple service configurations

## 🏗️ What This Sample Does

This sample extends the basic chatbot with DevOps capabilities:
- Query work items assigned to specific team members
- Count bugs and other work item types
- Retrieve recent work items from the project
- Get detailed information about specific work items
- Demonstrate real-world AI + API integration patterns

## 📁 Project Structure

```
02-devops-integration/
├── Program.cs              # Main application with DevOps integration
├── DevOpsPlugin.cs         # Custom Semantic Kernel plugin for Azure DevOps
├── DevOpsChatBot.csproj    # Project file with DevOps dependencies
├── appsettings.json        # Application configuration
├── .env.example            # Configuration template with DevOps settings
└── README.md              # This documentation
```

## 🛠️ Prerequisites

Before running this sample, ensure you have:

- ✅ **.NET 8.0 SDK** or higher installed
- ✅ **Azure OpenAI** service instance with a deployed model
- ✅ **Azure DevOps** organization and project
- ✅ **Personal Access Token** for Azure DevOps with work item read permissions

## 🚀 Quick Start

### 1. Configure Your API Settings

#### Azure OpenAI Configuration
```json
{
  "AzureOpenAI": {
    "DeploymentName": "gpt-4",
    "Endpoint": "https://your-instance.openai.azure.com/",
    "ApiKey": "your-api-key-here"
  }
}
```

#### Azure DevOps Configuration
```json
{
  "AzureDevOps": {
    "OrganizationUrl": "https://dev.azure.com/your-organization",
    "ProjectName": "your-project-name",
    "PersonalAccessToken": "your-pat-token-here"
  }
}
```

#### Using User Secrets (Recommended)
```bash
# Azure OpenAI settings
dotnet user-secrets set "AzureOpenAI:Endpoint" "https://your-instance.openai.azure.com/"
dotnet user-secrets set "AzureOpenAI:ApiKey" "your-api-key-here"
dotnet user-secrets set "AzureOpenAI:DeploymentName" "gpt-4"

# Azure DevOps settings  
dotnet user-secrets set "AzureDevOps:OrganizationUrl" "https://dev.azure.com/your-organization"
dotnet user-secrets set "AzureDevOps:ProjectName" "your-project-name"
dotnet user-secrets set "AzureDevOps:PersonalAccessToken" "your-pat-token-here"
```

### 2. Create Azure DevOps Personal Access Token

1. Go to Azure DevOps → User Settings → Personal Access Tokens
2. Create new token with **Work Items (Read)** permissions
3. Copy the token for configuration

### 3. Install Dependencies & Run
```bash
# Restore packages
dotnet restore

# Build the project
dotnet build

# Run the DevOps chatbot
dotnet run
```

### 4. Try DevOps Queries!
Once running, you can ask DevOps-specific questions:

```
🔧 DevOps ChatBot - Sample 02
===============================

Welcome to the DevOps ChatBot!
This AI assistant can help you with Azure DevOps queries using Semantic Kernel.

Try asking questions like:
• 'How many work items are assigned to John?'
• 'Show me recent bugs assigned to Sarah'
• 'What are the recent work items created?'
• 'Get details for work item 1234'

You: How many bugs are assigned to Alice?
Bot: Let me check the bugs assigned to Alice in your DevOps project...
[Bot queries Azure DevOps and returns real data]
```

## 🧠 Key Concepts Explained

### Custom Semantic Kernel Plugin
The `DevOpsPlugin` class demonstrates how to create custom plugins:

```csharp
[KernelFunction]
[Description("Get count of work items assigned to a specific person")]
public async Task<string> GetWorkItemCount(
    [Description("Name of the person (assignee)")] string assigneeName)
{
    // Implementation that calls Azure DevOps API
}
```

Key aspects:
- **`[KernelFunction]`**: Marks methods as callable by AI
- **`[Description]`**: Helps AI understand when to call the function
- **Parameter descriptions**: Guide AI on what data to pass

### Function Calling Flow
1. User asks: "How many bugs does John have?"
2. AI analyzes the request and identifies need for DevOps data
3. AI calls `GetBugCount("John")` function
4. Plugin queries Azure DevOps API using WIQL
5. Real data is returned and incorporated into AI response

### WIQL (Work Item Query Language)
The sample demonstrates WIQL queries:

```sql
SELECT [System.Id]
FROM WorkItems 
WHERE [System.AssignedTo] CONTAINS 'John' 
AND [System.WorkItemType] = 'Bug'
AND [System.State] <> 'Closed'
```

### Error Handling Strategy
Each plugin function includes comprehensive error handling:
- Connection failures
- Authentication errors
- Invalid queries
- Missing work items
- Network timeouts

## 🔍 Code Walkthrough

### 1. Plugin Registration
```csharp
var devOpsPlugin = new DevOpsPlugin(orgUrl, project, token);
kernel.Plugins.AddFromObject(devOpsPlugin, "DevOps");
```

### 2. Available Functions
- **`GetWorkItemCount`**: Count all work items for a person
- **`GetBugCount`**: Count bugs specifically for a person
- **`GetRecentWorkItems`**: Get recently created work items
- **`GetWorkItemDetails`**: Get detailed info for a specific work item ID

### 3. Configuration Validation
The app validates both Azure OpenAI and DevOps configurations, providing helpful error messages when settings are missing.

## 🐛 Troubleshooting

### Common Issues

**"Azure DevOps configuration missing!"**
- Solution: Configure all three DevOps settings in appsettings.json or user secrets

**"TF401444: Please provide a valid Personal Access Token"**
- Solution: Check your PAT has correct permissions and hasn't expired

**"TF200016: The following project does not exist"**
- Solution: Verify project name matches exactly (case sensitive)

**"VS403403: The request has been blocked"**
- Solution: Check organization URL format and network access

**WIQL query errors**
- Solution: Verify field names and query syntax in Azure DevOps

## 🎓 Learning Exercises

Try these exercises to deepen your understanding:

1. **Add New Functions**: Create functions for querying user stories or tasks
2. **Enhance Queries**: Add date filtering or priority-based queries
3. **Error Recovery**: Improve error handling with retry logic
4. **Data Formatting**: Format work item results in tables or lists
5. **Caching**: Add response caching to avoid repeated API calls
6. **Batch Operations**: Query multiple work items efficiently

## 🔗 From Sample 01 to Sample 02

### What's New
- **Custom Plugin**: DevOps functionality through plugin architecture
- **Real API Integration**: Actual data from Azure DevOps
- **Function Calling**: AI decides when to call functions
- **Enhanced Configuration**: Multiple service configurations
- **Production Patterns**: Error handling, validation, logging

### Key Differences
- **Sample 01**: Basic chat with general AI responses
- **Sample 02**: Specialized AI that can query real DevOps data

## 🔗 Next Steps

After mastering DevOps integration:

- **Sample 03**: [ServiceNow Integration](../03-servicenow-integration/) - Add incident management capabilities
- **Sample 04**: [Multi-Agent System](../04-multi-agent-system/) - Orchestrate DevOps and ServiceNow agents together

## 📚 Additional Resources

- [Azure DevOps REST API Documentation](https://learn.microsoft.com/en-us/rest/api/azure/devops/)
- [Work Item Query Language (WIQL)](https://learn.microsoft.com/en-us/azure/devops/boards/queries/wiql-syntax)
- [Semantic Kernel Plugin Development](https://learn.microsoft.com/en-us/semantic-kernel/concepts/plugins/)
- [Azure DevOps .NET Client Libraries](https://learn.microsoft.com/en-us/azure/devops/integrate/concepts/dotnet-client-libraries)

---
**💡 Pro Tip**: This plugin pattern is the foundation for integrating any REST API with Semantic Kernel. You can adapt this approach for GitHub, Jira, ServiceNow, or any other service your team uses!