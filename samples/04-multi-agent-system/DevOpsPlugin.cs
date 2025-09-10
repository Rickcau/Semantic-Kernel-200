using Microsoft.SemanticKernel;
using System.ComponentModel;
using System.Text;
using System.Text.Json;

namespace MultiAgentChatBot;

/// <summary>
/// Semantic Kernel plugin for Azure DevOps integration using REST API
/// Provides functions to query work items and project information
/// </summary>
public class DevOpsPlugin
{
    private readonly string _organizationUrl;
    private readonly string _projectName;
    private readonly string _personalAccessToken;
    private readonly HttpClient _httpClient;

    public DevOpsPlugin(string organizationUrl, string projectName, string personalAccessToken)
    {
        _organizationUrl = organizationUrl?.TrimEnd('/') ?? throw new ArgumentNullException(nameof(organizationUrl));
        _projectName = projectName ?? throw new ArgumentNullException(nameof(projectName));
        _personalAccessToken = personalAccessToken ?? throw new ArgumentNullException(nameof(personalAccessToken));
        
        _httpClient = new HttpClient();
        var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($":{_personalAccessToken}"));
        _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);
        _httpClient.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
    }

    [KernelFunction]
    [Description("Get count of work items assigned to a specific person")]
    public async Task<string> GetWorkItemCount(
        [Description("Name of the person (assignee)")] string assigneeName)
    {
        try
        {
            var wiqlQuery = $@"
                SELECT [System.Id]
                FROM WorkItems 
                WHERE [System.AssignedTo] CONTAINS '{assigneeName}' 
                AND [System.State] <> 'Closed'
                AND [System.State] <> 'Removed'";

            var result = await ExecuteWiqlQuery(wiqlQuery);
            var count = result?.workItems?.Length ?? 0;

            return $"Found {count} active work items assigned to {assigneeName}";
        }
        catch (Exception ex)
        {
            return $"Error querying work items: {ex.Message}";
        }
    }

    [KernelFunction]
    [Description("Get count of bugs assigned to a specific person")]
    public async Task<string> GetBugCount(
        [Description("Name of the person (assignee)")] string assigneeName)
    {
        try
        {
            var wiqlQuery = $@"
                SELECT [System.Id]
                FROM WorkItems 
                WHERE [System.AssignedTo] CONTAINS '{assigneeName}' 
                AND [System.WorkItemType] = 'Bug'
                AND [System.State] <> 'Closed'
                AND [System.State] <> 'Removed'";

            var result = await ExecuteWiqlQuery(wiqlQuery);
            var count = result?.workItems?.Length ?? 0;

            return $"Found {count} active bugs assigned to {assigneeName}";
        }
        catch (Exception ex)
        {
            return $"Error querying bugs: {ex.Message}";
        }
    }

    [KernelFunction]
    [Description("Get recent work items created in the project")]
    public async Task<string> GetRecentWorkItems(
        [Description("Number of days to look back, default is 7")] int days = 7)
    {
        try
        {
            var sinceDate = DateTime.Now.AddDays(-days).ToString("yyyy-MM-dd");

            var wiqlQuery = $@"
                SELECT [System.Id], [System.Title], [System.WorkItemType], [System.CreatedBy]
                FROM WorkItems 
                WHERE [System.CreatedDate] >= '{sinceDate}'
                ORDER BY [System.CreatedDate] DESC";

            var result = await ExecuteWiqlQuery(wiqlQuery);
            
            if (result?.workItems == null || result.workItems.Length == 0)
            {
                return $"No work items found in the last {days} days";
            }

            var summary = $"Recent work items (last {days} days):\n";
            foreach (var workItem in result.workItems.Take(10))
            {
                summary += $"• Work Item #{workItem.id}: Created in the last {days} days\n";
            }

            return summary;
        }
        catch (Exception ex)
        {
            return $"Error querying recent work items: {ex.Message}";
        }
    }

    [KernelFunction]
    [Description("Get work item details by ID")]
    public async Task<string> GetWorkItemDetails(
        [Description("Work item ID number")] int workItemId)
    {
        try
        {
            var url = $"{_organizationUrl}/{_projectName}/_apis/wit/workitems/{workItemId}?api-version=7.1";
            var response = await _httpClient.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                return $"Error retrieving work item {workItemId}: {response.StatusCode}";
            }

            var content = await response.Content.ReadAsStringAsync();
            var workItem = JsonSerializer.Deserialize<JsonElement>(content);

            var fields = workItem.GetProperty("fields");
            
            var details = $"Work Item #{workItemId}:\n";
            
            if (fields.TryGetProperty("System.Title", out var title))
                details += $"• Title: {title.GetString()}\n";
            
            if (fields.TryGetProperty("System.WorkItemType", out var type))
                details += $"• Type: {type.GetString()}\n";
            
            if (fields.TryGetProperty("System.State", out var state))
                details += $"• State: {state.GetString()}\n";
            
            if (fields.TryGetProperty("System.AssignedTo", out var assignedTo))
            {
                if (assignedTo.TryGetProperty("displayName", out var displayName))
                    details += $"• Assigned To: {displayName.GetString()}\n";
            }
            else
            {
                details += "• Assigned To: Unassigned\n";
            }

            return details;
        }
        catch (Exception ex)
        {
            return $"Error getting work item details: {ex.Message}";
        }
    }

    private async Task<WiqlResult?> ExecuteWiqlQuery(string query)
    {
        var url = $"{_organizationUrl}/{_projectName}/_apis/wit/wiql?api-version=7.1";
        
        var wiqlRequest = new { query = query };
        var json = JsonSerializer.Serialize(wiqlRequest);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(url, content);
        
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"WIQL query failed: {response.StatusCode}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<WiqlResult>(responseContent);
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}

// Data classes for JSON deserialization
public class WiqlResult
{
    public WorkItemReference[]? workItems { get; set; }
}

public class WorkItemReference
{
    public int id { get; set; }
    public string? url { get; set; }
}