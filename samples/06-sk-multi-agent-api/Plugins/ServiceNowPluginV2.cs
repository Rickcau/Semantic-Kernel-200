using gen_ai_api_agents.Models;
using Microsoft.SemanticKernel;
using ServiceNow.Prompts;
using System.ComponentModel;
using System.Text;
using System.Text.Json;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;


namespace gen_ai_api_agents.Plugins;


/// <summary>
/// Semantic Kernel plugin for Azure DevOps integration using REST API
/// Provides functions to query work items and project information
/// </summary>
public class ServiceNowPluginV2
{
    private readonly Kernel _kernel;

    /// <summary>
    /// Creates a ServiceNowPluginV2 with real Azure DevOps connection
    /// </summary>
    public ServiceNowPluginV2(Kernel kernel)
    {
        _kernel = kernel;
    }

    public async Task<WorkItemSearchResult> ExtactDevOpsDetails(string jsonResult)
    {
        var executionSettings = new OpenAIPromptExecutionSettings
        {
            ResponseFormat = typeof(WorkItemSearchResult)
        };

        var prompt = ServiceNowDevOpsPrompts.GetServiceNowDevOpsPrompt( jsonResult);
        var response = await _kernel.InvokePromptAsync(prompt, new(executionSettings));
        var searchResult = JsonSerializer.Deserialize<WorkItemSearchResult>(response.ToString());
        return searchResult ?? new WorkItemSearchResult();
    }

    [KernelFunction]
    [Description("Get count of incidents assigned to a specific person")]
    public async Task<string> GetIncidentsAssignedTo(
        [Description("Name or user ID of the assigned person")] string assignedTo)
    {
        try
        {
            var executionSettings = new OpenAIPromptExecutionSettings
            {
                ResponseFormat = typeof(WorkItemSearchResult)
            };
            // Let's simulate a ServiceNow API call to get incidents assigned to the user
            // Mock for now...
            var promptDevOps = ServiceNowDevOpsPrompts.GetServiceNowDevOpsPrompt(@"{
                'result': [
                    {
                        'comments_and_work_notes': 'This is a comment with no work item',
                        'sys_id': '1234567890abcdef',
                        'number': 'INC0010001'
                    },
                    {
                        'comments_and_work_notes': 'This is a comment with a DevOps work item BUG-12345',
                        'sys_id': 'abcdef1234567890',
                        'number': 'INC0010002'
                    }
                ]
            }");

            
            var response = await _kernel.InvokePromptAsync(promptDevOps, new(executionSettings));
            var searchResult = JsonSerializer.Deserialize<WorkItemSearchResult>(response.ToString());

            if (searchResult != null && searchResult.ItemFound)
            {
                return $"Found DevOps Item Work Item ID: {searchResult.WorkItem}";
            }
            return "No DevOps items found in the assigned incidents.";

        }
        catch (Exception ex)
        {
            return $"Error attempting to extract DevOps Items: {ex.Message}";
        }
    }
}