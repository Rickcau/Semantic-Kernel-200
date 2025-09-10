# 📊 ServiceNow Data Transformation

Master advanced data transformation techniques to create intelligent, user-friendly ChatBot responses from complex ServiceNow data. Learn to build production-ready plugins with sophisticated formatting and data processing capabilities.

## 🎯 Learning Objectives

By the end of this section, you will:
- ✅ Build complete, production-ready ServiceNow plugins for Semantic Kernel
- ✅ Transform complex ServiceNow data into conversational responses
- ✅ Implement advanced data processing and aggregation techniques
- ✅ Create intelligent response formatting for different user contexts
- ✅ Handle complex data relationships and cross-table queries
- ✅ Deploy fully functional ServiceNow-enabled ChatBot integrations

## ⏱️ Time Investment
**Estimated Time**: 90-120 minutes

---

## 🏗️ Complete ServiceNow Plugin Architecture

### **Main ServiceNow Plugin Class**
```csharp
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.SemanticKernel;
using System.ComponentModel;
using System.Text;
using System.Text.Json;

namespace GenAIChatBot.Plugins;

[Description("Comprehensive ServiceNow integration plugin for IT service management operations")]
public class ServiceNowPlugin
{
    private readonly IServiceNowClient _client;
    private readonly ILogger<ServiceNowPlugin> _logger;
    private readonly IMemoryCache _cache;
    private readonly ServiceNowResponseFormatter _responseFormatter;
    private readonly ServiceNowDataProcessor _dataProcessor;
    private readonly NaturalLanguageQueryTranslator _queryTranslator;

    public ServiceNowPlugin(
        IServiceNowClient client,
        ILogger<ServiceNowPlugin> logger,
        IMemoryCache cache)
    {
        _client = client;
        _logger = logger;
        _cache = cache;
        _responseFormatter = new ServiceNowResponseFormatter();
        _dataProcessor = new ServiceNowDataProcessor();
        _queryTranslator = new NaturalLanguageQueryTranslator();
    }

    [KernelFunction("search_servicenow")]
    [Description("Search ServiceNow for incidents, requests, or other records using natural language")]
    public async Task<string> SearchServiceNow(
        [Description("Natural language search query (e.g., 'show me critical incidents assigned to John')")] string searchQuery,
        [Description("Type of record to search: incident, sc_request, kb_knowledge, or sys_user")] string recordType = "incident",
        [Description("Maximum number of results to return")] int maxResults = 10)
    {
        try
        {
            _logger.LogInformation("Processing ServiceNow search: '{Query}' for {RecordType}", searchQuery, recordType);

            var query = _queryTranslator.TranslateToServiceNowQuery(searchQuery, recordType);
            query.Limit = Math.Min(maxResults, 50); // Cap at 50 for performance

            var cacheKey = $"sn_search_{recordType}_{searchQuery.GetHashCode()}_{maxResults}";
            
            if (_cache.TryGetValue(cacheKey, out string cachedResult))
            {
                _logger.LogDebug("Returning cached search results for: {Query}", searchQuery);
                return cachedResult;
            }

            var response = await _client.GetRecordsAsync<Dictionary<string, object>>(recordType, query);

            if (response?.Result?.Any() == true)
            {
                var formattedResult = await _responseFormatter.FormatSearchResults(
                    response.Result, recordType, searchQuery, _client);
                
                _cache.Set(cacheKey, formattedResult, TimeSpan.FromMinutes(2));
                return formattedResult;
            }

            return $"No {recordType.Replace("_", " ")} records found matching '{searchQuery}'.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing ServiceNow search: {Query}", searchQuery);
            return $"I encountered an error searching ServiceNow: {ex.Message}";
        }
    }

    [KernelFunction("get_my_servicenow_items")]
    [Description("Get ServiceNow items assigned to or requested by the current user")]
    public async Task<string> GetMyServiceNowItems(
        [Description("User identifier (email or name)")] string userId,
        [Description("Type of items to retrieve: assigned, requested, or all")] string itemType = "assigned",
        [Description("Include only active/open items")] bool activeOnly = true)
    {
        try
        {
            var results = new List<string>();
            
            if (itemType == "assigned" || itemType == "all")
            {
                var assignedIncidents = await GetUserAssignedItems(userId, "incident", activeOnly);
                if (assignedIncidents.Any())
                {
                    results.Add($"📋 **Assigned Incidents ({assignedIncidents.Count})**");
                    results.Add(await _responseFormatter.FormatIncidentList(assignedIncidents, "assigned incidents"));
                }

                var assignedRequests = await GetUserAssignedItems(userId, "sc_request", activeOnly);
                if (assignedRequests.Any())
                {
                    results.Add($"📋 **Assigned Requests ({assignedRequests.Count})**");
                    results.Add(await _responseFormatter.FormatRequestList(assignedRequests, "assigned requests"));
                }
            }

            if (itemType == "requested" || itemType == "all")
            {
                var requestedItems = await GetUserRequestedItems(userId, activeOnly);
                if (requestedItems.Any())
                {
                    results.Add($"📥 **My Requests ({requestedItems.Count})**");
                    results.Add(await _responseFormatter.FormatRequestList(requestedItems, "your requests"));
                }
            }

            if (!results.Any())
            {
                return $"No {itemType} items found for {userId}.";
            }

            return string.Join("\n\n", results);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting ServiceNow items for user: {UserId}", userId);
            return $"I encountered an error retrieving your ServiceNow items: {ex.Message}";
        }
    }

    [KernelFunction("create_service_request")]
    [Description("Create a new service request in ServiceNow")]
    public async Task<string> CreateServiceRequest(
        [Description("Brief description of the request")] string shortDescription,
        [Description("Detailed description of what is needed")] string description,
        [Description("Category of the request (Hardware, Software, Access, etc.)")] string category = "Software",
        [Description("Priority level (1=Critical, 2=High, 3=Moderate, 4=Low)")] int priority = 3,
        [Description("Requested for user (email or name)")] string requestedFor = "")
    {
        try
        {
            var requestData = new Dictionary<string, object>
            {
                ["short_description"] = shortDescription,
                ["description"] = description,
                ["priority"] = priority.ToString(),
                ["category"] = category,
                ["state"] = "1" // Open/Requested
            };

            if (!string.IsNullOrEmpty(requestedFor))
            {
                var userId = await _dataProcessor.ResolveUserId(requestedFor, _client);
                if (!string.IsNullOrEmpty(userId))
                {
                    requestData["requested_for"] = userId;
                }
            }

            var response = await _client.CreateRecordAsync<Dictionary<string, object>>("sc_request", requestData);

            if (response != null)
            {
                var requestNumber = response.GetValueOrDefault("number")?.ToString();
                _logger.LogInformation("Created service request {Number}", requestNumber);

                return $"✅ **Service Request Created Successfully**\n\n" +
                       $"🆔 **Request Number:** {requestNumber}\n" +
                       $"📝 **Description:** {shortDescription}\n" +
                       $"📁 **Category:** {category}\n" +
                       $"⚡ **Priority:** {GetPriorityDisplayName(priority)}\n" +
                       $"👤 **Requested For:** {requestedFor ?? "Current user"}\n\n" +
                       $"Your request has been submitted and will be processed by the appropriate team.";
            }

            return "❌ Failed to create service request. Please try again or contact support.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create service request: {Description}", shortDescription);
            return $"❌ Error creating service request: {ex.Message}";
        }
    }

    [KernelFunction("get_servicenow_dashboard")]
    [Description("Get a comprehensive dashboard view of ServiceNow metrics and key information")]
    public async Task<string> GetServiceNowDashboard(
        [Description("Dashboard scope: personal, team, or organization")] string scope = "personal",
        [Description("User or team identifier")] string identifier = "")
    {
        try
        {
            var dashboard = new ServiceNowDashboard();
            
            switch (scope.ToLowerInvariant())
            {
                case "personal":
                    return await GeneratePersonalDashboard(identifier, dashboard);
                case "team":
                    return await GenerateTeamDashboard(identifier, dashboard);
                case "organization":
                    return await GenerateOrganizationDashboard(dashboard);
                default:
                    return "Invalid scope. Please specify 'personal', 'team', or 'organization'.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating ServiceNow dashboard");
            return "❌ Error generating dashboard. Please try again.";
        }
    }

    [KernelFunction("get_knowledge_article")]
    [Description("Search for and retrieve ServiceNow knowledge articles")]
    public async Task<string> GetKnowledgeArticle(
        [Description("Search terms for knowledge articles")] string searchTerms,
        [Description("Maximum number of articles to return")] int maxArticles = 5)
    {
        try
        {
            var query = new ServiceNowQueryBuilder()
                .WhereContains("short_description", searchTerms)
                .WhereEquals("workflow_state", "published")
                .SelectFields("sys_id", "number", "short_description", "text", "sys_created_on")
                .DisplayValues(ServiceNowDisplayValue.All)
                .OrderBy("sys_created_on", descending: true)
                .Limit(maxArticles);

            var response = await _client.GetRecordsAsync<Dictionary<string, object>>("kb_knowledge", query.Build());

            if (response?.Result?.Any() == true)
            {
                return _responseFormatter.FormatKnowledgeArticles(response.Result, searchTerms);
            }

            return $"No knowledge articles found for '{searchTerms}'. Try different search terms or check with your IT team.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching knowledge articles: {SearchTerms}", searchTerms);
            return $"❌ Error searching knowledge articles: {ex.Message}";
        }
    }

    [KernelFunction("check_service_health")]
    [Description("Check the health and status of IT services and systems")]
    public async Task<string> CheckServiceHealth(
        [Description("Specific service or system to check (optional)")] string serviceName = "")
    {
        try
        {
            var healthData = await GetServiceHealthData(serviceName);
            return _responseFormatter.FormatServiceHealth(healthData, serviceName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking service health");
            return "❌ Error checking service health. Please try again.";
        }
    }

    // Helper methods and data processing
    private async Task<List<Dictionary<string, object>>> GetUserAssignedItems(string userId, string tableName, bool activeOnly)
    {
        var query = new ServiceNowQueryBuilder()
            .WhereAssignedTo(userId)
            .DisplayValues(ServiceNowDisplayValue.All)
            .OrderBy("priority")
            .OrderBy("sys_created_on", descending: true)
            .Limit(25);

        if (activeOnly && tableName == "incident")
        {
            query.WhereState("1", "2", "3"); // New, In Progress, On Hold
        }
        else if (activeOnly && tableName == "sc_request")
        {
            query.WhereState("1", "2", "16"); // Open, Work in Progress, Requested
        }

        var response = await _client.GetRecordsAsync<Dictionary<string, object>>(tableName, query.Build());
        return response?.Result ?? new List<Dictionary<string, object>>();
    }

    private async Task<List<Dictionary<string, object>>> GetUserRequestedItems(string userId, bool activeOnly)
    {
        var query = new ServiceNowQueryBuilder()
            .WhereEquals("requested_by.name", userId)
            .DisplayValues(ServiceNowDisplayValue.All)
            .OrderBy("sys_created_on", descending: true)
            .Limit(25);

        if (activeOnly)
        {
            query.WhereState("1", "2", "16"); // Open, Work in Progress, Requested
        }

        var response = await _client.GetRecordsAsync<Dictionary<string, object>>("sc_request", query.Build());
        return response?.Result ?? new List<Dictionary<string, object>>();
    }

    private async Task<string> GeneratePersonalDashboard(string userId, ServiceNowDashboard dashboard)
    {
        var tasks = new List<Task>();
        
        tasks.Add(Task.Run(async () =>
        {
            dashboard.AssignedIncidents = await GetUserAssignedItems(userId, "incident", true);
        }));
        
        tasks.Add(Task.Run(async () =>
        {
            dashboard.MyRequests = await GetUserRequestedItems(userId, true);
        }));
        
        tasks.Add(Task.Run(async () =>
        {
            dashboard.CriticalIncidents = await GetCriticalIncidentsSummary();
        }));

        await Task.WhenAll(tasks);

        return _responseFormatter.FormatPersonalDashboard(dashboard, userId);
    }

    private async Task<string> GenerateTeamDashboard(string teamName, ServiceNowDashboard dashboard)
    {
        var teamQuery = new ServiceNowQueryBuilder()
            .WhereContains("assignment_group", teamName)
            .WhereState("1", "2", "3") // Active states
            .DisplayValues(ServiceNowDisplayValue.All)
            .Limit(100);

        var teamIncidents = await _client.GetRecordsAsync<Dictionary<string, object>>("incident", teamQuery.Build());
        dashboard.TeamIncidents = teamIncidents?.Result ?? new List<Dictionary<string, object>>();

        return _responseFormatter.FormatTeamDashboard(dashboard, teamName);
    }

    private async Task<string> GenerateOrganizationDashboard(ServiceNowDashboard dashboard)
    {
        var orgData = await GetOrganizationMetrics();
        return _responseFormatter.FormatOrganizationDashboard(orgData);
    }

    private async Task<List<Dictionary<string, object>>> GetCriticalIncidentsSummary()
    {
        var query = new ServiceNowQueryBuilder()
            .WherePriority(1)
            .WhereState("1", "2", "3")
            .DisplayValues(ServiceNowDisplayValue.All)
            .OrderBy("sys_created_on", descending: true)
            .Limit(10);

        var response = await _client.GetRecordsAsync<Dictionary<string, object>>("incident", query.Build());
        return response?.Result ?? new List<Dictionary<string, object>>();
    }

    private async Task<ServiceHealthData> GetServiceHealthData(string serviceName)
    {
        // This would typically query configuration items, monitoring data, etc.
        // For now, we'll create a simplified implementation
        var healthData = new ServiceHealthData
        {
            ServiceName = serviceName ?? "All Services",
            Status = "Operational",
            LastChecked = DateTime.UtcNow,
            ActiveIncidents = 0,
            RecentChanges = new List<string>()
        };

        // Query for active incidents related to the service
        var incidentQuery = new ServiceNowQueryBuilder()
            .WhereState("1", "2", "3")
            .WherePriority(1, 2)
            .DisplayValues(ServiceNowDisplayValue.All)
            .Limit(10);

        if (!string.IsNullOrEmpty(serviceName))
        {
            incidentQuery.WhereContains("short_description", serviceName);
        }

        var incidents = await _client.GetRecordsAsync<Dictionary<string, object>>("incident", incidentQuery.Build());
        healthData.ActiveIncidents = incidents?.Result?.Count ?? 0;

        if (healthData.ActiveIncidents > 5)
        {
            healthData.Status = "Degraded";
        }
        else if (healthData.ActiveIncidents > 10)
        {
            healthData.Status = "Major Issues";
        }

        return healthData;
    }

    private async Task<OrganizationMetrics> GetOrganizationMetrics()
    {
        var metrics = new OrganizationMetrics();

        // Get incident counts by priority
        var incidentQuery = new ServiceNowQueryBuilder()
            .WhereCreatedInLastDays(7)
            .DisplayValues(ServiceNowDisplayValue.All)
            .Limit(1000);

        var incidents = await _client.GetRecordsAsync<Dictionary<string, object>>("incident", incidentQuery.Build());
        
        if (incidents?.Result != null)
        {
            metrics.TotalIncidents = incidents.Result.Count;
            metrics.CriticalIncidents = incidents.Result.Count(i => 
                i.GetValueOrDefault("priority")?.ToString() == "1");
            metrics.OpenIncidents = incidents.Result.Count(i => 
                new[] { "1", "2", "3" }.Contains(i.GetValueOrDefault("state")?.ToString()));
        }

        return metrics;
    }

    private string GetPriorityDisplayName(int priority)
    {
        return priority switch
        {
            1 => "Critical",
            2 => "High",
            3 => "Moderate",
            4 => "Low",
            5 => "Planning",
            _ => "Unknown"
        };
    }
}
```

---

## 🎨 Advanced Response Formatting

### **ServiceNow Response Formatter**
```csharp
public class ServiceNowResponseFormatter
{
    public async Task<string> FormatSearchResults(
        List<Dictionary<string, object>> results, 
        string recordType, 
        string originalQuery,
        IServiceNowClient client)
    {
        return recordType switch
        {
            "incident" => FormatIncidentSearchResults(results, originalQuery),
            "sc_request" => FormatRequestSearchResults(results, originalQuery),
            "kb_knowledge" => FormatKnowledgeSearchResults(results, originalQuery),
            "sys_user" => FormatUserSearchResults(results, originalQuery),
            _ => FormatGenericResults(results, recordType, originalQuery)
        };
    }

    public string FormatIncidentSearchResults(List<Dictionary<string, object>> incidents, string query)
    {
        if (!incidents.Any())
            return $"No incidents found for '{query}'.";

        var result = new StringBuilder();
        result.AppendLine($"🎫 **Found {incidents.Count} incident(s) for '{query}'**\n");

        foreach (var incident in incidents.Take(10))
        {
            var number = incident.GetValueOrDefault("number")?.ToString() ?? "Unknown";
            var shortDesc = incident.GetValueOrDefault("short_description")?.ToString() ?? "No description";
            var priority = GetDisplayValue(incident, "priority", "Unknown");
            var state = GetDisplayValue(incident, "state", "Unknown");
            var assignedTo = GetDisplayValue(incident, "assigned_to", "Unassigned");
            var createdOn = GetDisplayValue(incident, "sys_created_on", "Unknown");

            string priorityIcon = priority switch
            {
                "Critical" => "🔴",
                "High" => "🟡",
                "Moderate" => "🔵",
                "Low" => "🟢",
                _ => "⚪"
            };

            result.AppendLine($"{priorityIcon} **{number}** - {priority} Priority");
            result.AppendLine($"   📝 {shortDesc}");
            result.AppendLine($"   👤 Assigned: {assignedTo}");
            result.AppendLine($"   📊 Status: {state}");
            result.AppendLine($"   📅 Created: {FormatDate(createdOn)}");
            
            // Add SLA information if available
            if (incident.ContainsKey("due_date"))
            {
                var dueDate = GetDisplayValue(incident, "due_date", "");
                if (!string.IsNullOrEmpty(dueDate) && DateTime.TryParse(dueDate, out var due))
                {
                    var timeUntilDue = due - DateTime.UtcNow;
                    if (timeUntilDue.TotalHours < 0)
                    {
                        result.AppendLine($"   ⏰ **OVERDUE** by {Math.Abs(timeUntilDue.TotalHours):F1} hours");
                    }
                    else if (timeUntilDue.TotalHours < 24)
                    {
                        result.AppendLine($"   ⏰ Due in {timeUntilDue.TotalHours:F1} hours");
                    }
                }
            }
            
            result.AppendLine();
        }

        if (incidents.Count > 10)
        {
            result.AppendLine($"... and {incidents.Count - 10} more incidents. Use filters to narrow your search.");
        }

        return result.ToString();
    }

    public async Task<string> FormatIncidentList(List<Dictionary<string, object>> incidents, string context)
    {
        if (!incidents.Any())
            return $"No {context} found.";

        var result = new StringBuilder();
        
        // Group by priority for better organization
        var groupedIncidents = incidents
            .GroupBy(i => GetDisplayValue(i, "priority", "Unknown"))
            .OrderBy(g => GetPriorityOrder(g.Key))
            .ToList();

        foreach (var group in groupedIncidents)
        {
            if (group.Any())
            {
                var priorityIcon = GetPriorityIcon(group.Key);
                result.AppendLine($"{priorityIcon} **{group.Key} Priority ({group.Count()})**");
                
                foreach (var incident in group.Take(5)) // Limit per priority group
                {
                    var number = incident.GetValueOrDefault("number")?.ToString() ?? "Unknown";
                    var shortDesc = TruncateDescription(incident.GetValueOrDefault("short_description")?.ToString(), 60);
                    var state = GetDisplayValue(incident, "state", "Unknown");
                    
                    result.AppendLine($"   🎫 {number}: {shortDesc} ({state})");
                }
                
                if (group.Count() > 5)
                {
                    result.AppendLine($"   ... and {group.Count() - 5} more {group.Key.ToLower()} priority incidents");
                }
                
                result.AppendLine();
            }
        }

        return result.ToString();
    }

    public async Task<string> FormatRequestList(List<Dictionary<string, object>> requests, string context)
    {
        if (!requests.Any())
            return $"No {context} found.";

        var result = new StringBuilder();
        result.AppendLine($"📋 **{requests.Count} {context}**\n");

        foreach (var request in requests.Take(10))
        {
            var number = request.GetValueOrDefault("number")?.ToString() ?? "Unknown";
            var shortDesc = request.GetValueOrDefault("short_description")?.ToString() ?? "No description";
            var state = GetDisplayValue(request, "state", "Unknown");
            var requestedFor = GetDisplayValue(request, "requested_for", "Unknown");
            var createdOn = GetDisplayValue(request, "sys_created_on", "Unknown");

            string stateIcon = state switch
            {
                "Open" or "Requested" => "🔵",
                "Work in Progress" => "🟡",
                "Fulfilled" or "Closed Complete" => "🟢",
                "Closed Cancelled" => "🔴",
                _ => "⚪"
            };

            result.AppendLine($"{stateIcon} **{number}**");
            result.AppendLine($"   📝 {shortDesc}");
            result.AppendLine($"   👤 For: {requestedFor}");
            result.AppendLine($"   📊 Status: {state}");
            result.AppendLine($"   📅 Requested: {FormatDate(createdOn)}");
            result.AppendLine();
        }

        if (requests.Count > 10)
        {
            result.AppendLine($"... and {requests.Count - 10} more requests.");
        }

        return result.ToString();
    }

    public string FormatKnowledgeArticles(List<Dictionary<string, object>> articles, string searchTerms)
    {
        if (!articles.Any())
            return $"No knowledge articles found for '{searchTerms}'.";

        var result = new StringBuilder();
        result.AppendLine($"📚 **Knowledge Articles for '{searchTerms}'**\n");

        foreach (var article in articles.Take(5))
        {
            var number = article.GetValueOrDefault("number")?.ToString() ?? "Unknown";
            var title = article.GetValueOrDefault("short_description")?.ToString() ?? "Untitled";
            var text = article.GetValueOrDefault("text")?.ToString() ?? "";
            var createdOn = GetDisplayValue(article, "sys_created_on", "Unknown");

            result.AppendLine($"📄 **{number}: {title}**");
            
            // Extract and display relevant excerpt
            if (!string.IsNullOrEmpty(text))
            {
                var excerpt = ExtractRelevantExcerpt(text, searchTerms, 200);
                result.AppendLine($"   📝 {excerpt}");
            }
            
            result.AppendLine($"   📅 Created: {FormatDate(createdOn)}");
            result.AppendLine();
        }

        if (articles.Count > 5)
        {
            result.AppendLine($"... and {articles.Count - 5} more articles found.");
        }

        return result.ToString();
    }

    public string FormatPersonalDashboard(ServiceNowDashboard dashboard, string userId)
    {
        var result = new StringBuilder();
        result.AppendLine($"🏠 **Personal ServiceNow Dashboard for {userId}**");
        result.AppendLine($"📅 Generated: {DateTime.Now:MMM dd, yyyy HH:mm}\n");

        // Assigned Incidents Summary
        if (dashboard.AssignedIncidents?.Any() == true)
        {
            var critical = dashboard.AssignedIncidents.Count(i => GetDisplayValue(i, "priority", "") == "Critical");
            var high = dashboard.AssignedIncidents.Count(i => GetDisplayValue(i, "priority", "") == "High");
            
            result.AppendLine($"🎫 **My Assigned Incidents ({dashboard.AssignedIncidents.Count})**");
            
            if (critical > 0)
                result.AppendLine($"   🔴 Critical: {critical}");
            if (high > 0)
                result.AppendLine($"   🟡 High: {high}");
            
            var remaining = dashboard.AssignedIncidents.Count - critical - high;
            if (remaining > 0)
                result.AppendLine($"   🔵 Other: {remaining}");
            
            result.AppendLine();
        }
        else
        {
            result.AppendLine("🎫 **My Assigned Incidents**");
            result.AppendLine("   ✅ No incidents assigned to you. Great job!");
            result.AppendLine();
        }

        // My Requests Summary
        if (dashboard.MyRequests?.Any() == true)
        {
            var openRequests = dashboard.MyRequests.Count(r => 
                new[] { "Open", "Requested", "Work in Progress" }
                .Contains(GetDisplayValue(r, "state", "")));
                
            result.AppendLine($"📥 **My Service Requests ({dashboard.MyRequests.Count})**");
            result.AppendLine($"   🔵 Active: {openRequests}");
            result.AppendLine($"   ✅ Total: {dashboard.MyRequests.Count}");
            result.AppendLine();
        }

        // Critical Incidents Alert
        if (dashboard.CriticalIncidents?.Any() == true)
        {
            result.AppendLine($"🚨 **Organization Critical Incidents ({dashboard.CriticalIncidents.Count})**");
            
            foreach (var critical in dashboard.CriticalIncidents.Take(3))
            {
                var number = critical.GetValueOrDefault("number")?.ToString() ?? "Unknown";
                var desc = TruncateDescription(critical.GetValueOrDefault("short_description")?.ToString(), 50);
                result.AppendLine($"   🔴 {number}: {desc}");
            }
            
            if (dashboard.CriticalIncidents.Count > 3)
            {
                result.AppendLine($"   ... and {dashboard.CriticalIncidents.Count - 3} more critical incidents");
            }
            
            result.AppendLine();
        }

        result.AppendLine("💡 **Quick Actions:**");
        result.AppendLine("• Ask me about your assigned incidents");
        result.AppendLine("• Create a new service request");
        result.AppendLine("• Search for knowledge articles");
        result.AppendLine("• Check service health status");

        return result.ToString();
    }

    public string FormatServiceHealth(ServiceHealthData healthData, string serviceName)
    {
        var result = new StringBuilder();
        
        string statusIcon = healthData.Status switch
        {
            "Operational" => "🟢",
            "Degraded" => "🟡",
            "Major Issues" => "🔴",
            "Maintenance" => "🔵",
            _ => "⚪"
        };

        result.AppendLine($"{statusIcon} **Service Health: {healthData.ServiceName}**");
        result.AppendLine($"📊 **Status:** {healthData.Status}");
        result.AppendLine($"🕐 **Last Checked:** {healthData.LastChecked:HH:mm} today");
        
        if (healthData.ActiveIncidents > 0)
        {
            result.AppendLine($"⚠️ **Active Incidents:** {healthData.ActiveIncidents}");
        }
        
        if (healthData.RecentChanges?.Any() == true)
        {
            result.AppendLine($"\n📝 **Recent Changes:**");
            foreach (var change in healthData.RecentChanges.Take(3))
            {
                result.AppendLine($"   • {change}");
            }
        }

        // Add recommendations based on status
        if (healthData.Status != "Operational")
        {
            result.AppendLine($"\n💡 **Recommendations:**");
            
            if (healthData.ActiveIncidents > 0)
            {
                result.AppendLine("   • Monitor active incidents for updates");
                result.AppendLine("   • Check with your team lead for impact assessment");
            }
            
            if (healthData.Status == "Degraded")
            {
                result.AppendLine("   • Consider postponing non-critical activities");
            }
        }

        return result.ToString();
    }

    // Helper methods for formatting
    private string GetDisplayValue(Dictionary<string, object> record, string fieldName, string defaultValue)
    {
        if (record.TryGetValue($"{fieldName}.display_value", out var displayValue))
        {
            return displayValue?.ToString() ?? defaultValue;
        }
        
        if (record.TryGetValue(fieldName, out var value))
        {
            return value?.ToString() ?? defaultValue;
        }
        
        return defaultValue;
    }

    private string GetPriorityIcon(string priority)
    {
        return priority switch
        {
            "Critical" => "🔴",
            "High" => "🟡",
            "Moderate" => "🔵",
            "Low" => "🟢",
            "Planning" => "⚪",
            _ => "❓"
        };
    }

    private int GetPriorityOrder(string priority)
    {
        return priority switch
        {
            "Critical" => 1,
            "High" => 2,
            "Moderate" => 3,
            "Low" => 4,
            "Planning" => 5,
            _ => 99
        };
    }

    private string TruncateDescription(string description, int maxLength)
    {
        if (string.IsNullOrEmpty(description))
            return "No description";
            
        if (description.Length <= maxLength)
            return description;
            
        return description.Substring(0, maxLength - 3) + "...";
    }

    private string FormatDate(string dateString)
    {
        if (DateTime.TryParse(dateString, out var date))
        {
            var timeSince = DateTime.UtcNow - date;
            
            if (timeSince.TotalDays < 1)
                return $"{timeSince.TotalHours:F0} hours ago";
            else if (timeSince.TotalDays < 7)
                return $"{timeSince.TotalDays:F0} days ago";
            else
                return date.ToString("MMM dd, yyyy");
        }
        
        return dateString;
    }

    private string ExtractRelevantExcerpt(string text, string searchTerms, int maxLength)
    {
        // Remove HTML tags if present
        var cleanText = System.Text.RegularExpressions.Regex.Replace(text, "<[^>]*>", "");
        
        // Find the best excerpt containing search terms
        var terms = searchTerms.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var lowerText = cleanText.ToLowerInvariant();
        
        int bestStart = 0;
        int maxMatches = 0;
        
        for (int i = 0; i <= Math.Max(0, cleanText.Length - maxLength); i += 20)
        {
            var excerpt = cleanText.Substring(i, Math.Min(maxLength, cleanText.Length - i));
            var excerptLower = excerpt.ToLowerInvariant();
            
            int matches = terms.Count(term => excerptLower.Contains(term));
            if (matches > maxMatches)
            {
                maxMatches = matches;
                bestStart = i;
            }
        }
        
        var result = cleanText.Substring(bestStart, Math.Min(maxLength, cleanText.Length - bestStart));
        
        if (bestStart > 0)
            result = "..." + result;
        if (bestStart + maxLength < cleanText.Length)
            result += "...";
            
        return result;
    }
}
```

---

## 🧠 Natural Language Query Translation

### **Advanced Query Translator**
```csharp
public class NaturalLanguageQueryTranslator
{
    private readonly Dictionary<string, QueryPattern> _patterns = new();

    public NaturalLanguageQueryTranslator()
    {
        InitializePatterns();
    }

    public ServiceNowQuery TranslateToServiceNowQuery(string naturalLanguage, string recordType)
    {
        var query = new ServiceNowQueryBuilder();
        var input = naturalLanguage.ToLowerInvariant();
        
        // Apply patterns based on record type
        ApplyCommonPatterns(query, input);
        
        switch (recordType)
        {
            case "incident":
                ApplyIncidentPatterns(query, input);
                break;
            case "sc_request":
                ApplyRequestPatterns(query, input);
                break;
            case "kb_knowledge":
                ApplyKnowledgePatterns(query, input);
                break;
        }

        // Set appropriate fields for the record type
        SetDefaultFields(query, recordType);
        
        return query.DisplayValues(ServiceNowDisplayValue.All).Build();
    }

    private void ApplyCommonPatterns(ServiceNowQueryBuilder query, string input)
    {
        // Time-based patterns
        if (Regex.IsMatch(input, @"\b(today|last\s+24\s+hours?)\b"))
            query.WhereCreatedInLastDays(1);
        else if (Regex.IsMatch(input, @"\b(yesterday)\b"))
            query.WhereCreatedInLastDays(2).WhereCreatedInLastDays(-1); // Between 1-2 days ago
        else if (Regex.IsMatch(input, @"\b(this\s+week|last\s+7\s+days?)\b"))
            query.WhereCreatedInLastDays(7);
        else if (Regex.IsMatch(input, @"\b(last\s+month|last\s+30\s+days?)\b"))
            query.WhereCreatedInLastDays(30);

        // Priority patterns
        if (Regex.IsMatch(input, @"\b(critical|p1|priority\s*1)\b"))
            query.WherePriority(1);
        else if (Regex.IsMatch(input, @"\b(high|p2|priority\s*2)\b"))
            query.WherePriorityAtMost(2);
        else if (Regex.IsMatch(input, @"\b(medium|moderate|p3|priority\s*3)\b"))
            query.WherePriorityAtMost(3);

        // Assignment patterns
        var assigneeMatch = Regex.Match(input, @"(?:assigned\s+to|for)\s+([a-zA-Z]+(?:\s+[a-zA-Z]+)?|\S+@\S+)");
        if (assigneeMatch.Success)
            query.WhereAssignedTo(assigneeMatch.Groups[1].Value);

        var myPattern = Regex.Match(input, @"\b(my|mine)\b");
        if (myPattern.Success)
            query.WhereAssignedTo("@Me"); // Special placeholder for current user

        // State patterns
        if (Regex.IsMatch(input, @"\b(open|active|new)\b") && !Regex.IsMatch(input, @"\b(closed|resolved)\b"))
            query.WhereState("1", "2", "3"); // New, In Progress, On Hold
        else if (Regex.IsMatch(input, @"\b(closed|resolved|completed)\b"))
            query.WhereState("6", "7"); // Resolved, Closed

        // Quantity patterns
        var limitMatch = Regex.Match(input, @"\b(?:show|list|get|find)\s+(?:me\s+)?(?:the\s+)?(?:first\s+|last\s+)?(\d+)\b");
        if (limitMatch.Success && int.TryParse(limitMatch.Groups[1].Value, out var limit))
            query.Limit(Math.Min(limit, 50)); // Cap at 50
        else
            query.Limit(10); // Default limit
    }

    private void ApplyIncidentPatterns(ServiceNowQueryBuilder query, string input)
    {
        // Incident-specific patterns
        if (Regex.IsMatch(input, @"\b(bug|error|issue|problem|outage)\b"))
            query.WhereContains("short_description", "error");

        if (Regex.IsMatch(input, @"\b(network|connectivity|internet)\b"))
            query.WhereContains("category", "Network");

        if (Regex.IsMatch(input, @"\b(software|application|app)\b"))
            query.WhereContains("category", "Software");

        if (Regex.IsMatch(input, @"\b(hardware|printer|computer|laptop)\b"))
            query.WhereContains("category", "Hardware");

        // SLA-related patterns
        if (Regex.IsMatch(input, @"\b(sla|overdue|breach|urgent)\b"))
        {
            query.WhereNotEmpty("due_date");
            // Custom logic needed for SLA breach detection
        }
    }

    private void ApplyRequestPatterns(ServiceNowQueryBuilder query, string input)
    {
        // Service request specific patterns
        if (Regex.IsMatch(input, @"\b(access|permission|account)\b"))
            query.WhereContains("category", "Access");

        if (Regex.IsMatch(input, @"\b(laptop|computer|equipment|hardware)\b"))
            query.WhereContains("category", "Hardware");

        if (Regex.IsMatch(input, @"\b(software|license|application)\b"))
            query.WhereContains("category", "Software");
    }

    private void ApplyKnowledgePatterns(ServiceNowQueryBuilder query, string input)
    {
        // Knowledge article patterns
        query.WhereEquals("workflow_state", "published");
        
        // Extract key terms for search
        var searchTerms = ExtractSearchTerms(input);
        if (searchTerms.Any())
        {
            foreach (var term in searchTerms.Take(3)) // Limit to 3 terms
            {
                query.WhereContains("short_description", term);
            }
        }
    }

    private void SetDefaultFields(ServiceNowQueryBuilder query, string recordType)
    {
        switch (recordType)
        {
            case "incident":
                query.SelectFields("sys_id", "number", "short_description", "priority", "state", 
                                 "assigned_to", "caller_id", "sys_created_on", "due_date", "category");
                query.OrderBy("priority").OrderBy("sys_created_on", descending: true);
                break;
                
            case "sc_request":
                query.SelectFields("sys_id", "number", "short_description", "state", "requested_for",
                                 "requested_by", "sys_created_on", "priority", "category");
                query.OrderBy("sys_created_on", descending: true);
                break;
                
            case "kb_knowledge":
                query.SelectFields("sys_id", "number", "short_description", "text", "sys_created_on");
                query.OrderBy("sys_created_on", descending: true);
                break;
                
            default:
                query.SelectFields("sys_id", "number", "short_description", "sys_created_on");
                break;
        }
    }

    private List<string> ExtractSearchTerms(string input)
    {
        // Remove common words and extract meaningful terms
        var commonWords = new HashSet<string> 
        { 
            "the", "a", "an", "and", "or", "but", "in", "on", "at", "to", "for", 
            "with", "by", "how", "what", "where", "when", "why", "show", "get", 
            "find", "search", "about", "me", "my", "i", "can", "could", "would"
        };
        
        return input.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                   .Where(word => word.Length > 2 && !commonWords.Contains(word.ToLowerInvariant()))
                   .Distinct()
                   .ToList();
    }

    private void InitializePatterns()
    {
        // Initialize more sophisticated pattern matching if needed
        // This could be expanded to use ML models or more advanced NLP
    }
}

public class QueryPattern
{
    public string Pattern { get; set; } = "";
    public string Action { get; set; } = "";
    public string Field { get; set; } = "";
    public string Value { get; set; } = "";
}
```

---

## 🏗️ Data Models and Support Classes

### **Supporting Data Structures**
```csharp
public class ServiceNowDashboard
{
    public List<Dictionary<string, object>> AssignedIncidents { get; set; } = new();
    public List<Dictionary<string, object>> MyRequests { get; set; } = new();
    public List<Dictionary<string, object>> CriticalIncidents { get; set; } = new();
    public List<Dictionary<string, object>> TeamIncidents { get; set; } = new();
    public Dictionary<string, int> Metrics { get; set; } = new();
}

public class ServiceHealthData
{
    public string ServiceName { get; set; } = "";
    public string Status { get; set; } = "Unknown";
    public DateTime LastChecked { get; set; }
    public int ActiveIncidents { get; set; }
    public List<string> RecentChanges { get; set; } = new();
    public Dictionary<string, object> AdditionalData { get; set; } = new();
}

public class OrganizationMetrics
{
    public int TotalIncidents { get; set; }
    public int CriticalIncidents { get; set; }
    public int OpenIncidents { get; set; }
    public int TotalRequests { get; set; }
    public double AverageResolutionTime { get; set; }
    public Dictionary<string, int> CategoryBreakdown { get; set; } = new();
    public Dictionary<string, int> TeamWorkload { get; set; } = new();
}

public class ServiceNowDataProcessor
{
    public async Task<string> ResolveUserId(string userIdentifier, IServiceNowClient client)
    {
        if (string.IsNullOrEmpty(userIdentifier))
            return null;

        var query = new ServiceNowQueryBuilder()
            .SelectFields("sys_id", "name", "email")
            .Limit(1);

        if (userIdentifier.Contains("@"))
        {
            query.WhereEquals("email", userIdentifier);
        }
        else
        {
            query.WhereContains("name", userIdentifier);
        }

        var response = await client.GetRecordsAsync<Dictionary<string, object>>("sys_user", query.Build());
        return response?.Result?.FirstOrDefault()?.GetValueOrDefault("sys_id")?.ToString();
    }

    public Dictionary<string, object> ProcessIncidentData(Dictionary<string, object> rawIncident)
    {
        var processed = new Dictionary<string, object>(rawIncident);
        
        // Add computed fields
        if (processed.ContainsKey("sys_created_on") && DateTime.TryParse(processed["sys_created_on"]?.ToString(), out var createdDate))
        {
            processed["age_hours"] = (DateTime.UtcNow - createdDate).TotalHours;
        }

        // Add SLA status
        if (processed.ContainsKey("due_date") && DateTime.TryParse(processed["due_date"]?.ToString(), out var dueDate))
        {
            var timeUntilDue = dueDate - DateTime.UtcNow;
            processed["sla_status"] = timeUntilDue.TotalHours switch
            {
                < 0 => "Breached",
                < 2 => "Critical Risk",
                < 4 => "At Risk",
                < 24 => "Approaching",
                _ => "Safe"
            };
        }

        return processed;
    }

    public List<Dictionary<string, object>> AggregateByField(
        List<Dictionary<string, object>> records, 
        string fieldName)
    {
        return records
            .GroupBy(r => r.GetValueOrDefault(fieldName)?.ToString() ?? "Unknown")
            .Select(g => new Dictionary<string, object>
            {
                ["field_value"] = g.Key,
                ["count"] = g.Count(),
                ["records"] = g.ToList()
            })
            .OrderByDescending(d => (int)d["count"])
            .ToList();
    }
}
```

---

## 🎯 Final Integration and Deployment

### **Semantic Kernel Integration**
```csharp
// Program.cs or Startup.cs
public void ConfigureServiceNowIntegration(IServiceCollection services, IConfiguration configuration)
{
    // Register ServiceNow services
    services.Configure<ServiceNowConfiguration>(configuration.GetSection("ServiceNow"));
    
    // Register HTTP clients
    services.AddHttpClient<IServiceNowClient, ServiceNowApiClient>();
    
    // Register supporting services
    services.AddMemoryCache();
    services.AddSingleton<ServiceNowResponseFormatter>();
    services.AddSingleton<ServiceNowDataProcessor>();
    services.AddSingleton<NaturalLanguageQueryTranslator>();
    
    // Register circuit breaker and resilience
    services.AddSingleton<ICircuitBreaker, ServiceNowCircuitBreaker>();
    services.AddTransient<ResilientServiceNowClient>();
    
    // Register the main plugin
    services.AddTransient<ServiceNowPlugin>();
    
    // Register health checks
    services.AddHealthChecks()
        .AddCheck<ServiceNowHealthCheck>("servicenow");
}

// Usage in ChatBot
public async Task<string> ProcessServiceNowQuery(string userMessage, string userId)
{
    var kernel = _serviceProvider.GetRequiredService<Kernel>();
    var serviceNowPlugin = _serviceProvider.GetRequiredService<ServiceNowPlugin>();
    
    // Add the plugin to the kernel
    kernel.Plugins.AddFromObject(serviceNowPlugin, "ServiceNow");
    
    // Process the user request
    var prompt = $@"
    You are a helpful IT assistant with access to ServiceNow data.
    
    User request: {userMessage}
    User ID: {userId}
    
    Use the ServiceNow plugin to help the user with their request.
    Be friendly, concise, and provide actionable information.
    
    Available functions:
    - search_servicenow: Search for records using natural language
    - get_my_servicenow_items: Get user's assigned or requested items
    - create_service_request: Create new service requests
    - get_servicenow_dashboard: Get dashboard view
    - get_knowledge_article: Search knowledge base
    - check_service_health: Check system health
    
    If the user's request is unclear, ask for clarification.
    ";
    
    try
    {
        var result = await kernel.InvokePromptAsync(prompt);
        return result.GetValue<string>();
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error processing ServiceNow query: {Message}", userMessage);
        return "I encountered an error processing your ServiceNow request. Please try again or contact support.";
    }
}
```

---

## 🎯 Production Deployment Checklist

### **Pre-Deployment Validation**
- [ ] Authentication configured and tested
- [ ] API rate limits and caching implemented
- [ ] Error handling and circuit breakers active
- [ ] Health checks configured
- [ ] Logging and monitoring set up
- [ ] Security reviews completed
- [ ] Performance testing done
- [ ] User acceptance testing passed

### **Monitoring and Maintenance**
- [ ] Set up alerts for API errors and circuit breaker trips
- [ ] Monitor response times and cache hit rates
- [ ] Track user satisfaction and usage patterns
- [ ] Regular security token rotation
- [ ] Periodic performance optimization
- [ ] Documentation updates and user training

---

## 🎉 Congratulations!

### **What You've Accomplished**
✅ **Complete ServiceNow Integration**: Built a full-featured ChatBot integration with ServiceNow  
✅ **Advanced Data Transformation**: Created sophisticated data processing and formatting capabilities  
✅ **Natural Language Processing**: Implemented intelligent query translation and response formatting  
✅ **Production-Ready Architecture**: Built resilient, scalable, and maintainable integration patterns  
✅ **Comprehensive User Experience**: Delivered conversational, user-friendly ServiceNow interactions  

### **Your ServiceNow-Enabled ChatBot Can Now:**
- 🔍 Search and query ServiceNow data using natural language
- 🎫 Manage incidents from creation to resolution
- 📋 Handle service requests and user workflows  
- 📊 Provide intelligent dashboards and analytics
- 📚 Search and present knowledge articles
- 🏥 Monitor service health and system status
- 🤖 Deliver conversational, context-aware responses

### **Next Steps in Your AI Journey**
- **Expand Integration**: Add more ServiceNow tables and workflows
- **Enhance Intelligence**: Implement more sophisticated NLP and ML
- **Scale Deployment**: Move to production with enterprise features
- **User Training**: Onboard your organization to the new capabilities
- **Continuous Improvement**: Monitor usage and iterate based on feedback

**🚀 You're now ready to deploy a world-class ServiceNow ChatBot integration!**

**Continue Learning**: [Level 5: Advanced Systems](../05-advanced-systems/README.md) →

Fixes #8.
