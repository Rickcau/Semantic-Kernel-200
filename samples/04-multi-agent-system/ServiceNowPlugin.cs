using Microsoft.SemanticKernel;
using System.ComponentModel;
using System.Text;
using System.Text.Json;

namespace MultiAgentChatBot;

/// <summary>
/// Semantic Kernel plugin for ServiceNow integration using REST API
/// Provides functions to query incidents, requests, and other ServiceNow data
/// </summary>
public class ServiceNowPlugin
{
    private readonly string _instanceUrl;
    private readonly string _username;
    private readonly string _password;
    private readonly HttpClient _httpClient;

    public ServiceNowPlugin(string instanceUrl, string username, string password)
    {
        _instanceUrl = instanceUrl?.TrimEnd('/') ?? throw new ArgumentNullException(nameof(instanceUrl));
        _username = username ?? throw new ArgumentNullException(nameof(username));
        _password = password ?? throw new ArgumentNullException(nameof(password));
        
        _httpClient = new HttpClient();
        var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_username}:{_password}"));
        _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);
        _httpClient.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
    }

    [KernelFunction]
    [Description("Get count of incidents with specified priority level")]
    public async Task<string> GetIncidentCount(
        [Description("Priority level (1=Critical, 2=High, 3=Moderate, 4=Low, 5=Planning)")] string priority = "1")
    {
        try
        {
            var query = $"priority={priority}&active=true";
            var result = await QueryServiceNowTable("incident", query);
            
            if (result?.result == null)
            {
                return $"No incidents found with priority {priority}";
            }

            var count = result.result.Length;
            var priorityText = GetPriorityText(priority);
            
            return $"Found {count} active {priorityText} priority incidents";
        }
        catch (Exception ex)
        {
            return $"Error querying incidents: {ex.Message}";
        }
    }

    [KernelFunction]
    [Description("Get count of incidents assigned to a specific person")]
    public async Task<string> GetIncidentsAssignedTo(
        [Description("Name or user ID of the assigned person")] string assignedTo)
    {
        try
        {
            var query = $"assigned_to.name={assignedTo}&active=true";
            var result = await QueryServiceNowTable("incident", query);
            
            if (result?.result == null)
            {
                return $"No active incidents found assigned to {assignedTo}";
            }

            var count = result.result.Length;
            return $"Found {count} active incidents assigned to {assignedTo}";
        }
        catch (Exception ex)
        {
            return $"Error querying incidents: {ex.Message}";
        }
    }

    [KernelFunction]
    [Description("Get recent incidents created in the last specified days")]
    public async Task<string> GetRecentIncidents(
        [Description("Number of days to look back, default is 7")] int days = 7)
    {
        try
        {
            var sinceDate = DateTime.Now.AddDays(-days).ToString("yyyy-MM-dd");
            var query = $"sys_created_on>={sinceDate}&active=true";
            
            var result = await QueryServiceNowTable("incident", query);
            
            if (result?.result == null || result.result.Length == 0)
            {
                return $"No incidents found in the last {days} days";
            }

            var summary = $"Recent incidents (last {days} days):\n";
            foreach (var incident in result.result.Take(10))
            {
                var number = incident.GetProperty("number").GetString();
                var shortDescription = incident.GetProperty("short_description").GetString();
                var priority = incident.GetProperty("priority").GetString();
                var priorityText = GetPriorityText(priority);
                
                summary += $"• {number}: {shortDescription} ({priorityText} priority)\n";
            }

            return summary;
        }
        catch (Exception ex)
        {
            return $"Error querying recent incidents: {ex.Message}";
        }
    }

    [KernelFunction]
    [Description("Get incident details by number")]
    public async Task<string> GetIncidentDetails(
        [Description("Incident number (e.g., INC0000123)")] string incidentNumber)
    {
        try
        {
            var query = $"number={incidentNumber}";
            var result = await QueryServiceNowTable("incident", query);
            
            if (result?.result == null || result.result.Length == 0)
            {
                return $"Incident {incidentNumber} not found";
            }

            var incident = result.result[0];
            
            var details = $"Incident {incidentNumber}:\n";
            details += $"• Short Description: {incident.GetProperty("short_description").GetString()}\n";
            details += $"• State: {GetIncidentState(incident.GetProperty("state").GetString())}\n";
            details += $"• Priority: {GetPriorityText(incident.GetProperty("priority").GetString())}\n";
            details += $"• Category: {incident.GetProperty("category").GetString()}\n";
            
            if (incident.TryGetProperty("assigned_to", out var assignedTo) && 
                assignedTo.TryGetProperty("display_value", out var assignedToName))
            {
                details += $"• Assigned To: {assignedToName.GetString()}\n";
            }
            else
            {
                details += "• Assigned To: Unassigned\n";
            }

            details += $"• Created: {incident.GetProperty("sys_created_on").GetString()}\n";

            return details;
        }
        catch (Exception ex)
        {
            return $"Error getting incident details: {ex.Message}";
        }
    }

    [KernelFunction]
    [Description("Get count of change requests with specified state")]
    public async Task<string> GetChangeRequestCount(
        [Description("State of change requests (e.g., 'New', 'Assess', 'Authorize', 'Scheduled', 'Implement')")] string state = "New")
    {
        try
        {
            var query = $"state.display_value={state}";
            var result = await QueryServiceNowTable("change_request", query);
            
            if (result?.result == null)
            {
                return $"No change requests found with state '{state}'";
            }

            var count = result.result.Length;
            return $"Found {count} change requests in '{state}' state";
        }
        catch (Exception ex)
        {
            return $"Error querying change requests: {ex.Message}";
        }
    }

    private async Task<ServiceNowResponse?> QueryServiceNowTable(string table, string query)
    {
        var url = $"{_instanceUrl}/api/now/table/{table}?{query}&sysparm_limit=100";
        
        var response = await _httpClient.GetAsync(url);
        
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"ServiceNow query failed: {response.StatusCode}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<ServiceNowResponse>(responseContent);
    }

    private static string GetPriorityText(string? priority)
    {
        return priority switch
        {
            "1" => "Critical",
            "2" => "High", 
            "3" => "Moderate",
            "4" => "Low",
            "5" => "Planning",
            _ => $"Priority {priority}"
        };
    }

    private static string GetIncidentState(string? state)
    {
        return state switch
        {
            "1" => "New",
            "2" => "In Progress",
            "3" => "On Hold",
            "6" => "Resolved",
            "7" => "Closed",
            "8" => "Canceled",
            _ => $"State {state}"
        };
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}

// Data classes for JSON deserialization
public class ServiceNowResponse
{
    public JsonElement[]? result { get; set; }
}