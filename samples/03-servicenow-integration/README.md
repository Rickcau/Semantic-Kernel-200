# 🎫 Sample 03: ServiceNow Integration ChatBot

This is the third sample in our GenAI ChatBot learning series. It builds upon the previous samples by adding ServiceNow ITSM integration through a custom Semantic Kernel plugin, demonstrating how to query incidents, change requests, and other ServiceNow data.

## 🎯 What You'll Learn

- **ServiceNow API Integration**: Connecting to ServiceNow REST APIs
- **ITSM Data Querying**: Working with incidents, change requests, and tickets
- **Authentication Patterns**: Basic authentication with ServiceNow
- **Data Transformation**: Converting ServiceNow responses into readable format
- **Multi-Service Architecture**: Combining AI with enterprise ITSM platforms
- **Production API Patterns**: Error handling, filtering, and pagination

## 🏗️ What This Sample Does

This sample extends the chatbot with ServiceNow ITSM capabilities:
- Query incidents by priority level (Critical, High, Moderate, Low)
- Find incidents assigned to specific team members
- Retrieve recent incidents from the ServiceNow instance
- Get detailed information about specific incidents
- Query change requests by state
- Demonstrate enterprise ITSM + AI integration patterns

## 📁 Project Structure

```
03-servicenow-integration/
├── Program.cs              # Main application with ServiceNow integration
├── ServiceNowPlugin.cs     # Custom Semantic Kernel plugin for ServiceNow
├── ServiceNowChatBot.csproj # Project file with ServiceNow dependencies
├── appsettings.json        # Application configuration
├── .env.example            # Configuration template with ServiceNow settings
└── README.md              # This documentation
```

## 🛠️ Prerequisites

Before running this sample, ensure you have:

- ✅ **.NET 8.0 SDK** or higher installed
- ✅ **Azure OpenAI** service instance with a deployed model
- ✅ **ServiceNow** developer instance or access to ServiceNow production
- ✅ **ServiceNow credentials** with incident and change request read permissions

## 🚀 Quick Start

### 1. Get ServiceNow Developer Instance (Free)

If you don't have ServiceNow access:
1. Go to [ServiceNow Developer Program](https://developer.service-now.com/)
2. Sign up for a free developer instance
3. Note your instance URL (e.g., `https://dev12345.service-now.com`)
4. Use your ServiceNow username/password

### 2. Configure Your API Settings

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

#### ServiceNow Configuration
```json
{
  "ServiceNow": {
    "InstanceUrl": "https://your-instance.service-now.com",
    "Username": "your-servicenow-username", 
    "Password": "your-servicenow-password"
  }
}
```

#### Using User Secrets (Recommended)
```bash
# Azure OpenAI settings
dotnet user-secrets set "AzureOpenAI:Endpoint" "https://your-instance.openai.azure.com/"
dotnet user-secrets set "AzureOpenAI:ApiKey" "your-api-key-here"
dotnet user-secrets set "AzureOpenAI:DeploymentName" "gpt-4"

# ServiceNow settings  
dotnet user-secrets set "ServiceNow:InstanceUrl" "https://your-instance.service-now.com"
dotnet user-secrets set "ServiceNow:Username" "your-servicenow-username"
dotnet user-secrets set "ServiceNow:Password" "your-servicenow-password"
```

### 3. Install Dependencies & Run
```bash
# Restore packages
dotnet restore

# Build the project
dotnet build

# Run the ServiceNow chatbot
dotnet run
```

### 4. Try ServiceNow Queries!
Once running, you can ask ITSM-specific questions:

```
🎫 ServiceNow ChatBot - Sample 03
===================================

Welcome to the ServiceNow ChatBot!
This AI assistant can help you with ServiceNow queries using Semantic Kernel.

Try asking questions like:
• 'How many critical incidents are there?'
• 'Show me incidents assigned to John Smith'
• 'What are the recent incidents?'
• 'Get details for incident INC0000123'

You: How many critical incidents are open?
Bot: Let me check the critical incidents in your ServiceNow instance...
[Bot queries ServiceNow and returns real ITSM data]
```

## 🧠 Key Concepts Explained

### ServiceNow REST API Integration
The `ServiceNowPlugin` class demonstrates ServiceNow API integration:

```csharp
[KernelFunction]
[Description("Get count of incidents with specified priority level")]
public async Task<string> GetIncidentCount(
    [Description("Priority level (1=Critical, 2=High, 3=Moderate, 4=Low)")] string priority = "1")
{
    var query = $"priority={priority}&active=true";
    var result = await QueryServiceNowTable("incident", query);
    // Process and return results
}
```

### ServiceNow Query Patterns
The sample demonstrates common ServiceNow query patterns:
- **Table Queries**: `/api/now/table/{table}`
- **Filtering**: Using query parameters for conditions
- **Field Selection**: Requesting specific fields
- **Pagination**: Limiting results with `sysparm_limit`

### ITSM Function Categories
1. **Incident Management**: Query and analyze incident tickets
2. **Change Management**: Track change requests and approvals
3. **Assignment Tracking**: Find work assigned to specific people
4. **Trend Analysis**: Identify recent patterns and issues

### Data Transformation
ServiceNow returns coded values that need translation:
- Priority: `1=Critical, 2=High, 3=Moderate, 4=Low`
- State: `1=New, 2=In Progress, 3=On Hold, 6=Resolved, 7=Closed`

## 🔍 Code Walkthrough

### 1. Plugin Registration
```csharp
var serviceNowPlugin = new ServiceNowPlugin(instanceUrl, username, password);
kernel.Plugins.AddFromObject(serviceNowPlugin, "ServiceNow");
```

### 2. Available Functions
- **`GetIncidentCount`**: Count incidents by priority level
- **`GetIncidentsAssignedTo`**: Find incidents assigned to a person
- **`GetRecentIncidents`**: Get recently created incidents
- **`GetIncidentDetails`**: Get detailed info for a specific incident number
- **`GetChangeRequestCount`**: Count change requests by state

### 3. Authentication & HTTP Client
```csharp
var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_username}:{_password}"));
_httpClient.DefaultRequestHeaders.Authorization = 
    new AuthenticationHeaderValue("Basic", credentials);
```

## 🐛 Troubleshooting

### Common Issues

**"ServiceNow configuration missing!"**
- Solution: Configure all three ServiceNow settings in appsettings.json or user secrets

**"Unauthorized" or 401 errors**
- Solution: Verify username/password are correct and account isn't locked

**"User Not Found" errors**
- Solution: Check username format - might need domain\username or email

**"Connection refused" or timeout errors**
- Solution: Verify instance URL is correct and accessible

**Empty results for queries**
- Solution: Your ServiceNow instance may not have sample data - create test incidents

### ServiceNow Instance Issues

**Developer Instance Sleep Mode**
- ServiceNow developer instances "hibernate" after inactivity
- Solution: Login to ServiceNow web interface to "wake up" the instance

**Permission Errors**
- Solution: Ensure your user has proper roles (incident_manager, itil, etc.)

## 🎓 Learning Exercises

Try these exercises to deepen your understanding:

1. **Add New Functions**: Create functions for problem records or knowledge articles
2. **Enhanced Filtering**: Add date range filters for better queries
3. **Bulk Operations**: Query multiple items efficiently
4. **Custom Fields**: Access custom fields specific to your organization
5. **Advanced Queries**: Use ServiceNow's encoded query syntax
6. **State Transitions**: Add functions to update incident states
7. **Attachment Handling**: Query incidents with attachments

## 🔗 From Sample 02 to Sample 03

### What's New
- **ITSM Integration**: Enterprise service management capabilities
- **ServiceNow Plugin**: Custom plugin for incident and change management
- **Multi-System Queries**: AI can now query both DevOps and ITSM data
- **Enterprise Patterns**: Authentication, filtering, state management

### Key Differences
- **Sample 02**: Development-focused queries (DevOps work items)
- **Sample 03**: Operations-focused queries (ITSM incidents, changes)

## 🔗 Next Steps

After mastering ServiceNow integration:

- **Sample 04**: [Multi-Agent System](../04-multi-agent-system/) - Orchestrate DevOps, ServiceNow, and other agents together for comprehensive IT support

## 📚 Additional Resources

- [ServiceNow REST API Documentation](https://docs.servicenow.com/bundle/tokyo-application-development/page/integrate/inbound-rest/concept/c_RESTAPI.html)
- [ServiceNow Developer Program](https://developer.service-now.com/)
- [ServiceNow Table API Reference](https://docs.servicenow.com/bundle/tokyo-application-development/page/integrate/inbound-rest/reference/r_TableAPI-GET.html)
- [Semantic Kernel Plugin Development](https://learn.microsoft.com/en-us/semantic-kernel/concepts/plugins/)

## 🏢 Enterprise Considerations

### Security Best Practices
- Use service accounts with minimal required permissions
- Implement OAuth2 instead of basic authentication for production
- Rotate credentials regularly
- Log and monitor API access

### Performance Optimization  
- Implement response caching for frequently accessed data
- Use field selection to reduce payload size
- Implement proper pagination for large datasets
- Consider rate limiting and throttling

### Production Readiness
- Add comprehensive error handling and retry logic
- Implement circuit breaker patterns for resilience
- Add metrics and monitoring
- Use connection pooling for HTTP clients

---
**💡 Pro Tip**: This ServiceNow integration pattern works for many enterprise systems. You can adapt this approach for Jira Service Management, Remedy, or any ITSM platform with REST APIs!