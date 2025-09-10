# ServiceNow DevOps Integration with Semantic Kernel

## Overview
This sample demonstrates how to use Microsoft's Semantic Kernel to process ServiceNow incidents and identify references to DevOps work items within them. The application uses Azure OpenAI to analyze ServiceNow incident data and extract meaningful connections to DevOps work items, enabling better integration between these systems.

## Key Features
- Parse ServiceNow incident data using Large Language Models (LLMs)
- Extract DevOps work item references from incident comments
- Return structured output that can be easily processed by applications
- Demonstrate strong typing with response data for improved integration

## How It Works
1. The application loads a sample ServiceNow incident JSON response
2. It sends this data to an Azure OpenAI model using Semantic Kernel
3. The LLM analyzes the incident comments, looking for DevOps work item references
4. The results are returned in a structured format that can be deserialized into C# objects
5. Applications can then use this structured data to link ServiceNow incidents with DevOps work items

## Architecture
The sample uses:
- **.NET 8**: Latest .NET runtime for optimal performance and language features
- **Semantic Kernel 1.64.0**: Microsoft's SDK for working with LLMs
- **Azure OpenAI**: Providing the AI capabilities for text analysis
- **Structured JSON Output**: For predictable data format and easy integration with existing systems

## Configuration
The application uses appsettings.json and appsettings.Local.json for configuration:

```json
{
  "AzureOpenAI": {
    "DeploymentName": "gpt-4o",
    "Endpoint": "Your_Azure_OpenAI_Endpoint",
    "ApiKey": "Your_Azure_OpenAI_Key"
  }
}
```

## Sample Data
The example uses this sample ServiceNow incident data:
```json
{
  "result": [
    {
      "comments_and_work_notes": "This is a comment with no work item",
      "sys_id": "1234567890abcdef",
      "number": "INC0010001"
    },
    {
      "comments_and_work_notes": "This is a comment with a DevOps work item BUG-12345",
      "sys_id": "abcdef1234567890",
      "number": "INC0010002"
    }
  ]
}
```

## Response Model
The LLM's response is structured to match the `WorkItemSearchResult` class:

```csharp
public class WorkItemSearchResult
{
    public bool ItemFound { get; set; }
    public string WorkItem { get; set; } = string.Empty;
    public string Comments { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
}
```

## Use Cases
- **Service Desk Integration**: Connect ServiceNow tickets to related DevOps work items
- **Incident Management**: Track related bugs or features across systems
- **Reporting**: Generate reports showing relationships between incidents and work items
- **Automation**: Trigger DevOps workflows based on ServiceNow incident updates

## Getting Started

### Prerequisites
- .NET 8 SDK
- Azure OpenAI account with API access
- Basic understanding of Semantic Kernel

### Setup Instructions
1. Clone this repository
2. Update `appsettings.Local.json` with your Azure OpenAI credentials
3. Build the project: `dotnet build`
4. Run the sample: `dotnet run`

### Example Output
```
Response from ServiceNowDevOps Prompt:
{
  "item_found": true,
  "work_item": "BUG-12345",
  "comments": "This is a comment with a DevOps work item BUG-12345",
  "explanation": "I analyzed the JSON data and found a reference to a DevOps work item in the comment of incident INC0010002. The comment contains 'BUG-12345' which appears to be a reference to a DevOps bug work item."
}

Deserialized Response:
Item Found: true
Work Item: BUG-12345
Comments: This is a comment with a DevOps work item BUG-12345
Explanation: I analyzed the JSON data and found a reference to a DevOps work item...
```

## Extension Possibilities
- Connect to live ServiceNow APIs for real-time incident processing
- Link directly to Azure DevOps to update work items based on incidents
- Add more advanced NLP processing for complex incident analysis
- Implement two-way synchronization between systems

## Learn More
- [Microsoft Semantic Kernel](https://github.com/microsoft/semantic-kernel)
- [Azure OpenAI Service](https://azure.microsoft.com/en-us/products/ai-services/openai-service)
- [ServiceNow Integration Best Practices](https://docs.servicenow.com/bundle/utah-integrations-spintegrations/page/integrate/examples/concept/c_ServiceNowIntegrationBestPractices.html)