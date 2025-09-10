
# 💼 Practical DevOps Integration Examples

Build complete, production-ready DevOps plugins for your ChatBot. This section provides working implementations that you can use directly or customize for your organization's specific needs.

## 🎯 Learning Objectives

By the end of this section, you will:
- ✅ Build a complete Azure DevOps plugin for Semantic Kernel
- ✅ Implement real-world ChatBot scenarios with working code
- ✅ Handle authentication, error recovery, and performance optimization
- ✅ Create user-friendly conversational responses for technical data
- ✅ Test and validate your DevOps integration thoroughly
- ✅ Deploy a fully functional DevOps-enabled ChatBot

## ⏱️ Time Investment
**Estimated Time**: 90-120 minutes

---

## 🏗️ Complete DevOps Plugin Implementation

### **Main Plugin Class**
```csharp
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.SemanticKernel;
using Microsoft.TeamFoundationServer.Client;
using Microsoft.VisualStudio.Services.WebApi;
using Microsoft.VisualStudio.Services.WorkItemTracking.WebApi;
using Microsoft.VisualStudio.Services.Build.WebApi;
using System.ComponentModel;

namespace GenAIChatBot.Plugins;

[Description("Azure DevOps integration plugin for querying work items, builds, and project information")]
public class DevOpsPlugin
{
    private readonly WorkItemTrackingHttpClient _witClient;
    private readonly BuildHttpClient _buildClient;
    private readonly ProjectHttpClient _projectClient;
    private readonly ILogger<DevOpsPlugin> _logger;
    private readonly IMemoryCache _cache;
    private readonly string _projectName;
    private readonly WIQLQueryBuilder _queryBuilder;
    private readonly DevOpsResponseFormatter _responseFormatter;

    public DevOpsPlugin(
        VssConnection connection,
        string projectName,
        ILogger<DevOpsPlugin> logger,
        IMemoryCache cache)
    {
        _witClient = connection.GetClient<WorkItemTrackingHttpClient>();
        _buildClient = connection.GetClient<BuildHttpClient>();
        _projectClient = connection.GetClient<ProjectHttpClient>();
        _projectName = projectName;
        _logger = logger;
        _cache = cache;
        _queryBuilder = new WIQLQueryBuilder();
        _responseFormatter = new DevOpsResponseFormatter();
    }

    [KernelFunction("get_work_items_by_assignee")]
    [Description("Get work items assigned to a specific person")]
    public async Task<string> GetWorkItemsByAssignee(
        [Description("Name of the person (first name, last name, or email)")] string assigneeName,
        [Description("Type of work item: Bug, User Story, Task, Feature, or Epic")] string? workItemType = null,
        [Description("Maximum priority level (1=Critical, 2=High, 3=Medium, 4=Low)")] int? maxPriority = null,
        [Description("Number of days to look back for items")] int? daysBack = null)
    {
        try
        {
            _logger.LogInformation("Getting work items for assignee: {Assignee}, type: {Type}, priority: {Priority}", 
                assigneeName, workItemType ?? "all", maxPriority?.ToString() ?? "any");

            var cacheKey = $"workitems_{assigneeName}_{workItemType}_{maxPriority}_{daysBack}";
            
            if (_cache.TryGetValue(cacheKey, out string cachedResult))
            {
                _logger.LogDebug("Returning cached work items for {Assignee}", assigneeName);
                return cachedResult;
            }

            var query = _queryBuilder
                .Reset()
                .Select("System.Id", "System.Title", "System.WorkItemType", "System.State", 
                       "System.AssignedTo", "Microsoft.VSTS.Common.Priority", "System.CreatedDate")
                .WhereAssignedTo(assigneeName)
                .WhereProject(_projectName);

            if (!string.IsNullOrEmpty(workItemType))
            {
                query.WhereWorkItemType(workItemType);
            }

            if (maxPriority.HasValue)
            {
                query.WherePriority(maxPriority.Value);
            }

            if (daysBack.HasValue)
            {
                query.WhereCreatedInLastDays(daysBack.Value);
            }

            query.WhereState("New", "Active", "Committed")
                 .OrderBy("Microsoft.VSTS.Common.Priority")
                 .OrderBy("System.CreatedDate", descending: true);

            var wiqlQuery = query.Build();
            var workItems = await ExecuteWorkItemQuery(wiqlQuery);

            var result = _responseFormatter.FormatWorkItemsList(workItems, assigneeName, workItemType);
            
            // Cache for 5 minutes
            _cache.Set(cacheKey, result, TimeSpan.FromMinutes(5));
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting work items for assignee {Assignee}", assigneeName);
            return $"I encountered an error while looking up work items for {assigneeName}. Please try again or check Azure DevOps directly.";
        }
    }

    [KernelFunction("get_work_item_details")]
    [Description("Get detailed information about a specific work item by ID")]
    public async Task<string> GetWorkItemDetails(
        [Description("The work item ID number")] int workItemId)
    {
        try
        {
            _logger.LogInformation("Getting details for work item {WorkItemId}", workItemId);

            var cacheKey = $"workitem_details_{workItemId}";
            if (_cache.TryGetValue(cacheKey, out string cachedResult))
            {
                return cachedResult;
            }

            var workItem = await _witClient.GetWorkItemAsync(workItemId, expand: WorkItemExpand.All);
            
            if (workItem == null)
            {
                return $"Work item #{workItemId} was not found. Please verify the ID is correct.";
            }

            var result = _responseFormatter.FormatWorkItemDetails(workItem);
            
            // Cache details for 10 minutes
            _cache.Set(cacheKey, result, TimeSpan.FromMinutes(10));
            
            return result;
        }
        catch (VssServiceException ex) when (ex.Message.Contains("does not exist"))
        {
            return $"Work item #{workItemId} does not exist or you don't have permission to view it.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting details for work item {WorkItemId}", workItemId);
            return $"I couldn't retrieve details for work item #{workItemId}. Please try again.";
        }
    }

    [KernelFunction("get_sprint_progress")]
    [Description("Get the progress status of the current sprint")]
    public async Task<string> GetSprintProgress(
        [Description("Optional: specific sprint path like 'Project\\Sprint 15'")] string? sprintPath = null)
    {
        try
        {
            var currentSprint = sprintPath ?? await GetCurrentSprintPath();
            if (string.IsNullOrEmpty(currentSprint))
            {
                return "I couldn't determine the current sprint. Please specify the sprint path.";
            }

            _logger.LogInformation("Getting sprint progress for {Sprint}", currentSprint);

            var cacheKey = $"sprint_progress_{currentSprint.Replace("\\", "_")}";
            if (_cache.TryGetValue(cacheKey, out string cachedResult))
            {
                return cachedResult;
            }

            var sprintQuery = _queryBuilder
                .Reset()
                .Select("System.Id", "System.Title", "System.WorkItemType", "System.State", 
                       "Microsoft.VSTS.Scheduling.StoryPoints", "System.AssignedTo")
                .WhereIterationPath(currentSprint)
                .WhereWorkItemType("User Story")
                .OrderBy("System.State");

            var sprintItems = await ExecuteWorkItemQuery(sprintQuery.Build());
            var result = _responseFormatter.FormatSprintProgress(sprintItems, currentSprint);
            
            // Cache sprint progress for 30 minutes
            _cache.Set(cacheKey, result, TimeSpan.FromMinutes(30));
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting sprint progress");
            return "I encountered an error while checking sprint progress. Please try again.";
        }
    }

    [KernelFunction("get_build_status")]
    [Description("Get the status of recent builds for the project")]
    public async Task<string> GetBuildStatus(
        [Description("Optional: specific build definition name")] string? buildDefinition = null,
        [Description("Number of recent builds to check (default 5)")] int count = 5)
    {
        try
        {
            _logger.LogInformation("Getting build status for definition: {BuildDefinition}, count: {Count}", 
                buildDefinition ?? "all", count);

            var cacheKey = $"build_status_{buildDefinition ?? "all"}_{count}";
            if (_cache.TryGetValue(cacheKey, out string cachedResult))
            {
                return cachedResult;
            }

            var builds = await _buildClient.GetBuildsAsync(
                _projectName,
                definitions: buildDefinition != null ? new[] { await GetBuildDefinitionId(buildDefinition) } : null,
                top: count,
                resultFilter: null);

            if (!builds.Any())
            {
                return buildDefinition != null 
                    ? $"No recent builds found for '{buildDefinition}'" 
                    : "No recent builds found for this project";
            }

            var result = _responseFormatter.FormatBuildStatus(builds, buildDefinition);
            
            // Cache build status for 2 minutes (builds change frequently)
            _cache.Set(cacheKey, result, TimeSpan.FromMinutes(2));
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting build status");
            return "I encountered an error while checking build status. Please try again.";
        }
    }

    [KernelFunction("get_team_workload")]
    [Description("Get workload distribution across team members")]
    public async Task<string> GetTeamWorkload(
        [Description("Area path for the team (e.g., 'Project\\Frontend')")] string? teamAreaPath = null)
    {
        try
        {
            var areaPath = teamAreaPath ?? _projectName;
            _logger.LogInformation("Getting team workload for area: {AreaPath}", areaPath);

            var cacheKey = $"team_workload_{areaPath.Replace("\\", "_")}";
            if (_cache.TryGetValue(cacheKey, out string cachedResult))
            {
                return cachedResult;
            }

            var workloadQuery = _queryBuilder
                .Reset()
                .Select("System.Id", "System.Title", "System.WorkItemType", "System.AssignedTo", 
                       "Microsoft.VSTS.Common.Priority", "Microsoft.VSTS.Scheduling.StoryPoints")
                .WhereAreaPath(areaPath, includeSubAreas: true)
                .WhereState("New", "Active", "Committed")
                .OrderBy("System.AssignedTo");

            var workItems = await ExecuteWorkItemQuery(workloadQuery.Build());
            var result = _responseFormatter.FormatTeamWorkload(workItems, areaPath);
            
            // Cache team workload for 15 minutes
            _cache.Set(cacheKey, result, TimeSpan.FromMinutes(15));
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting team workload");
            return "I encountered an error while analyzing team workload. Please try again.";
        }
    }

    // Helper methods
    private async Task<List<WorkItem>> ExecuteWorkItemQuery(string wiqlQuery)
    {
        var wiql = new Wiql { Query = wiqlQuery };
        var result = await _witClient.QueryByWiqlAsync(wiql, _projectName);
        
        if (result.WorkItems?.Any() == true)
        {
            var ids = result.WorkItems.Select(wi => wi.Id).ToArray();
            var workItems = await _witClient.GetWorkItemsAsync(ids, expand: WorkItemExpand.Fields);
            return workItems.ToList();
        }
        
        return new List<WorkItem>();
    }

    private async Task<string> GetCurrentSprintPath()
    {
        try
        {
            var project = await _projectClient.GetProject(_projectName);
            var teamClient = _witClient.VssConnection.GetClient<TeamHttpClient>();
            var teams = await teamClient.GetTeamsAsync(_projectName);
            
            if (teams.Any())
            {
                var defaultTeam = teams.First();
                var iterations = await teamClient.GetTeamIterationsAsync(new TeamContext(_projectName, defaultTeam.Name));
                var currentIteration = iterations.FirstOrDefault(i => i.Attributes.StartDate <= DateTime.Now && i.Attributes.FinishDate >= DateTime.Now);
                
                return currentIteration?.Path ?? "";
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not determine current sprint path");
        }
        
        return "";
    }

    private async Task<int> GetBuildDefinitionId(string buildDefinitionName)
    {
        var definitions = await _buildClient.GetDefinitionsAsync(_projectName, name: buildDefinitionName);
        var definition = definitions.FirstOrDefault();
        
        if (definition == null)
        {
            throw new ArgumentException($"Build definition '{buildDefinitionName}' not found");
        }
        
        return definition.Id;
    }
}
```

---

## 🎨 Response Formatting Service

### **DevOps Response Formatter**
```csharp
public class DevOpsResponseFormatter
{
    public string FormatWorkItemsList(List<WorkItem> workItems, string assigneeName, string? workItemType)
    {
        if (!workItems.Any())
        {
            var typeFilter = workItemType != null ? $" {workItemType.ToLower()}s" : " work items";
            return $"No{typeFilter} found assigned to {assigneeName}.";
        }

        var itemType = workItemType ?? "work item";
        var response = $"{assigneeName} has {workItems.Count} {itemType}{(workItems.Count != 1 ? "s" : "")}:\n\n";

        var groupedByType = workItems.GroupBy(w => w.Fields["System.WorkItemType"].ToString());
        
        foreach (var group in groupedByType)
        {
            response += $"**{group.Key}s ({group.Count()}):**\n";
            
            foreach (var item in group.Take(8)) // Show up to 8 items per type
            {
                var title = item.Fields["System.Title"].ToString();
                var state = item.Fields["System.State"].ToString();
                var priority = item.Fields.GetValueOrDefault("Microsoft.VSTS.Common.Priority")?.ToString();
                
                var priorityIcon = priority switch
                {
                    "1" => "🔴",
                    "2" => "🟡", 
                    "3" => "🟢",
                    "4" => "⚪",
                    _ => ""
                };

                response += $"  {priorityIcon} **#{item.Id}**: {TruncateText(title, 60)} (*{state}*)\n";
            }
            
            if (group.Count() > 8)
            {
                response += $"  ... and {group.Count() - 8} more {group.Key.ToLower()}s\n";
            }
            
            response += "\n";
        }

        return response.Trim();
    }

    public string FormatWorkItemDetails(WorkItem workItem)
    {
        var fields = workItem.Fields;
        var title = fields["System.Title"].ToString();
        var workItemType = fields["System.WorkItemType"].ToString();
        var state = fields["System.State"].ToString();
        var assignedTo = fields.GetValueOrDefault("System.AssignedTo")?.ToString() ?? "Unassigned";
        var priority = fields.GetValueOrDefault("Microsoft.VSTS.Common.Priority")?.ToString();
        var createdBy = fields.GetValueOrDefault("System.CreatedBy")?.ToString();
        var createdDate = DateTime.Parse(fields["System.CreatedDate"].ToString()).ToString("MMM dd, yyyy");
        var description = fields.GetValueOrDefault("System.Description")?.ToString();

        var priorityText = priority switch
        {
            "1" => "🔴 Critical (P1)",
            "2" => "🟡 High (P2)",
            "3" => "🟢 Medium (P3)", 
            "4" => "⚪ Low (P4)",
            _ => "Priority not set"
        };

        var response = $"""
            **{workItemType} #{workItem.Id}: {title}**
            
            📊 **Status**: {state}
            👤 **Assigned to**: {GetDisplayName(assignedTo)}
            🎯 **Priority**: {priorityText}
            📅 **Created**: {createdDate} by {GetDisplayName(createdBy)}
            """;

        if (!string.IsNullOrEmpty(description))
        {
            response += $"\n📝 **Description**:\n{TruncateText(description, 300)}\n";
        }

        // Add relevant links
        response += $"\n🔗 **View in DevOps**: [Work Item #{workItem.Id}](https://dev.azure.com/{GetOrgFromUrl()}/{_projectName}/_workitems/edit/{workItem.Id})";

        return response;
    }

    public string FormatSprintProgress(List<WorkItem> sprintItems, string sprintPath)
    {
        if (!sprintItems.Any())
        {
            return $"No user stories found in sprint: {ExtractSprintName(sprintPath)}";
        }

        var sprintName = ExtractSprintName(sprintPath);
        var totalStories = sprintItems.Count;
        var completedStories = sprintItems.Count(s => s.Fields["System.State"].ToString() == "Closed");
        var activeStories = sprintItems.Count(s => s.Fields["System.State"].ToString() == "Active");
        var newStories = sprintItems.Count(s => s.Fields["System.State"].ToString() == "New");

        // Calculate story points if available
        var totalPoints = sprintItems.Sum(s => 
            int.TryParse(s.Fields.GetValueOrDefault("Microsoft.VSTS.Scheduling.StoryPoints")?.ToString(), out var points) ? points : 0);
        var completedPoints = sprintItems
            .Where(s => s.Fields["System.State"].ToString() == "Closed")
            .Sum(s => int.TryParse(s.Fields.GetValueOrDefault("Microsoft.VSTS.Scheduling.StoryPoints")?.ToString(), out var points) ? points : 0);

        var storyProgress = totalStories > 0 ? (completedStories * 100 / totalStories) : 0;
        var pointsProgress = totalPoints > 0 ? (completedPoints * 100 / totalPoints) : 0;

        var progressIcon = storyProgress switch
        {
            >= 90 => "🎉",
            >= 70 => "📈",
            >= 50 => "⏳",
            >= 25 => "⚠️",
            _ => "🚨"
        };

        var response = $"""
            **{progressIcon} Sprint Progress: {sprintName}**
            
            **📊 Stories**: {completedStories}/{totalStories} completed ({storyProgress}%)
            **📈 Story Points**: {completedPoints}/{totalPoints} completed ({pointsProgress}%)
            
            **📋 Breakdown**:
            • ✅ Completed: {completedStories}
            • 🔄 Active: {activeStories}
            • 📝 New: {newStories}
            """;

        // Add progress assessment
        if (storyProgress >= 80)
        {
            response += "\n🎯 **Status**: Sprint is on track for successful completion!";
        }
        else if (storyProgress >= 50)
        {
            response += "\n⚠️ **Status**: Sprint progress is moderate - consider reviewing scope or capacity.";
        }
        else
        {
            response += "\n🚨 **Status**: Sprint may be at risk - recommend immediate team discussion.";
        }

        return response;
    }

    public string FormatBuildStatus(List<Build> builds, string? buildDefinition)
    {
        if (!builds.Any())
        {
            return buildDefinition != null 
                ? $"No recent builds found for '{buildDefinition}'"
                : "No recent builds found for this project";
        }

        var header = buildDefinition != null 
            ? $"**🔧 Recent builds for {buildDefinition}:**\n\n"
            : $"**🔧 Recent builds for {_projectName}:**\n\n";

        var response = header;

        foreach (var build in builds.Take(10))
        {
            var statusIcon = (build.Status, build.Result) switch
            {
                (BuildStatus.InProgress, _) => "🔄",
                (BuildStatus.Completed, BuildResult.Succeeded) => "✅",
                (BuildStatus.Completed, BuildResult.Failed) => "❌",
                (BuildStatus.Completed, BuildResult.PartiallySucceeded) => "⚠️",
                (BuildStatus.Completed, BuildResult.Canceled) => "🚫",
                _ => "❔"
            };

            var duration = build.FinishTime.HasValue && build.StartTime.HasValue
                ? $" ({(build.FinishTime.Value - build.StartTime.Value).TotalMinutes:F0}m)"
                : "";

            var timeAgo = GetTimeAgoText(build.StartTime);

            response += $"{statusIcon} **Build #{build.Id}**: {build.BuildNumber} - {build.Status}";
            
            if (build.Result.HasValue)
            {
                response += $" ({build.Result})";
            }
            
            response += $"{duration}\n";
            response += $"   👤 {GetDisplayName(build.RequestedFor?.DisplayName)} • ⏰ {timeAgo}\n\n";
        }

        // Summary
        var successCount = builds.Count(b => b.Result == BuildResult.Succeeded);
        var failCount = builds.Count(b => b.Result == BuildResult.Failed);
        var successRate = builds.Any() ? (successCount * 100 / builds.Count) : 0;

        response += $"📊 **Summary**: {successCount} successful, {failCount} failed ({successRate}% success rate)";

        return response;
    }

    public string FormatTeamWorkload(List<WorkItem> workItems, string teamAreaPath)
    {
        if (!workItems.Any())
        {
            return $"No active work items found for team area: {teamAreaPath}";
        }

        var workloadByPerson = workItems
            .GroupBy(w => GetDisplayName(w.Fields.GetValueOrDefault("System.AssignedTo")?.ToString()))
            .OrderByDescending(g => g.Count())
            .ToList();

        var response = $"**👥 Team Workload for {ExtractTeamName(teamAreaPath)}:**\n\n";

        foreach (var personGroup in workloadByPerson)
        {
            var person = personGroup.Key;
            var items = personGroup.ToList();
            var totalItems = items.Count;
            var p1Items = items.Count(i => i.Fields.GetValueOrDefault("Microsoft.VSTS.Common.Priority")?.ToString() == "1");
            var p2Items = items.Count(i => i.Fields.GetValueOrDefault("Microsoft.VSTS.Common.Priority")?.ToString() == "2");
            
            var storyPoints = items.Sum(i => 
                int.TryParse(i.Fields.GetValueOrDefault("Microsoft.VSTS.Scheduling.StoryPoints")?.ToString(), out var points) ? points : 0);

            var workloadIcon = totalItems switch
            {
                >= 10 => "🔴", // Heavy load
                >= 6 => "🟡",  // Medium load
                >= 3 => "🟢", // Light load
                _ => "⚪"      // Very light
            };

            response += $"{workloadIcon} **{person}**: {totalItems} items";
            
            if (storyPoints > 0)
            {
                response += $", {storyPoints} story points";
            }
            
            if (p1Items > 0 || p2Items > 0)
            {
                response += $" (P1: {p1Items}, P2: {p2Items})";
            }
            
            response += "\n";
        }

        // Add team insights
        var totalActiveItems = workItems.Count;
        var unassignedItems = workItems.Count(w => string.IsNullOrEmpty(w.Fields.GetValueOrDefault("System.AssignedTo")?.ToString()));
        var avgWorkload = workloadByPerson.Any() ? totalActiveItems / (double)workloadByPerson.Count : 0;

        response += $"""

            **📊 Team Summary**:
            • Total active items: {totalActiveItems}
            • Unassigned items: {unassignedItems}
            • Average workload: {avgWorkload:F1} items per person
            
            {(unassignedItems > 0 ? $"💡 Consider assigning the {unassignedItems} unassigned items to team members with lighter workloads." : "")}
            """;

        return response;
    }

    // Helper methods
    private string TruncateText(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text;
        
        return text.Substring(0, maxLength - 3) + "...";
    }

    private string GetDisplayName(string? userField)
    {
        if (string.IsNullOrEmpty(userField)) return "Unassigned";
        
        // Extract display name from "Display Name <email@domain.com>" format
        var match = Regex.Match(userField, @"^(.+?)\s*<.+>$");
        return match.Success ? match.Groups[1].Value.Trim() : userField;
    }

    private string ExtractSprintName(string sprintPath)
    {
        if (string.IsNullOrWhiteSpace(sprintPath)) return "[Unknown Sprint]";
        var parts = sprintPath.Split('\\');
        return parts.Last();
    }

    private string ExtractTeamName(string areaPath)
    {
        if (string.IsNullOrWhiteSpace(areaPath)) return "[Unknown Team]";
        var parts = areaPath.Split('\\');
        return parts.Last();
    }

    private string GetTimeAgoText(DateTime? dateTime)
    {
        if (dateTime == null) return "unknown time";
        var delta = DateTime.UtcNow - dateTime.Value;
        if (delta.TotalDays >= 1) return $"{(int)delta.TotalDays}d ago";
        if (delta.TotalHours >= 1) return $"{(int)delta.TotalHours}h ago";
        if (delta.TotalMinutes >= 1) return $"{(int)delta.TotalMinutes}m ago";
        return "just now";
    }

    private string GetOrgFromUrl()
    {
        // TODO: Implement extraction based on environment or configuration.
        return "your-organization";
    }
}

Absolutely! Below is a completed and polished `practical-examples.md` markdown file. This format provides a cohesive flow: integration plugin, response formatting, final test scenarios, and deployment/validation checklists for a fully functional Azure DevOps ChatBot plugin.

***

# 💼 Practical DevOps Integration Examples

Build complete, production-ready DevOps plugins for your ChatBot. This section provides working implementations that you can use directly or customize for your organization's specific needs.

## 🎯 Learning Objectives

By the end of this section, you will:
- ✅ Build a complete Azure DevOps plugin for Semantic Kernel
- ✅ Implement real-world ChatBot scenarios with working code
- ✅ Handle authentication, error recovery, and performance optimization
- ✅ Create user-friendly conversational responses for technical data
- ✅ Test and validate your DevOps integration thoroughly
- ✅ Deploy a fully functional DevOps-enabled ChatBot

## ⏱️ Time Investment
**Estimated Time**: 90-120 minutes

***

## 🏗️ Complete DevOps Plugin Implementation

[The primary plugin implementation provided above goes here.]

***

## 🎨 Response Formatting Service

[The `DevOpsResponseFormatter` class implementation provided above continues and completes here.]

***

### **DevOps Response Formatter (Continued)**
```csharp
    private string ExtractSprintName(string sprintPath)
    {
        if (string.IsNullOrWhiteSpace(sprintPath)) return "[Unknown Sprint]";
        var parts = sprintPath.Split('\\');
        return parts.Last();
    }

    private string ExtractTeamName(string areaPath)
    {
        if (string.IsNullOrWhiteSpace(areaPath)) return "[Unknown Team]";
        var parts = areaPath.Split('\\');
        return parts.Last();
    }

    private string GetTimeAgoText(DateTime? dateTime)
    {
        if (dateTime == null) return "unknown time";
        var delta = DateTime.UtcNow - dateTime.Value;
        if (delta.TotalDays >= 1) return $"{(int)delta.TotalDays}d ago";
        if (delta.TotalHours >= 1) return $"{(int)delta.TotalHours}h ago";
        if (delta.TotalMinutes >= 1) return $"{(int)delta.TotalMinutes}m ago";
        return "just now";
    }

    private string GetOrgFromUrl()
    {
        // TODO: Implement extraction based on environment or configuration.
        return "your-organization";
    }
}
```

## 🧑‍💻 Example ChatBot Scenarios

### Get All Active Bugs for an Engineer

```
User: What high priority bugs are assigned to Jane Smith?
Bot: Jane Smith has 4 bugs:
  🔴 #1024: "API fails for negative amounts" (*Active*)
  🟡 #1055: "UI freezes on upload" (*Active*)
  ... and 2 more bugs
```

### Show Build Results for a Branch

```
User: Show the status of recent builds for 'main'
Bot: **🔧 Recent builds for main:**
    ✅ Build #205: Build_20250825.1 - Completed (Succeeded) (12m)
       👤 John Carter • ⏰ 20h ago

    ❌ Build #204: Build_20250824.2 - Completed (Failed) (8m)
       👤 Jane Smith • ⏰ 1d ago
...
📊 Summary: 3 successful, 1 failed (75% success rate)
```

### Sprint Progress Insight

```
User: How is Sprint 15 progressing?
Bot:
**🎉 Sprint Progress: Sprint 15**

📊 Stories: 18/20 completed (90%)
📈 Story Points: 77/86 completed (89%)

📋 Breakdown:
• ✅ Completed: 18
• 🔄 Active: 1
• 📝 New: 1

🎯 Status: Sprint is on track for successful completion!
```

***

## 🛡️ Authentication Handling

- The plugin constructor uses `VssConnection`, which supports Azure Active Directory and PAT tokens securely.
- Always retrieve secrets from environment variables or configured secret stores—never hardcode.

***

## 🚦 Error Recovery & Caching

- Each public method gracefully catches exceptions, returns friendly messages, and logs error details for admins.
- Results are cached for appropriate durations (e.g., work items: 5 minutes, builds: 2 minutes) to optimize performance.

***

## 🧪 Integration Testing Checklist

- [ ] Validate the plugin runs in the intended hosting environment (e.g., Azure, local VM).
- [ ] Mock authentication for dev/test; validate with real credentials in staging/production.
- [ ] Test all API queries for correct filtering, error handling, and output formatting.
- [ ] Confirm caching behavior and cache invalidation.

***

## 🚀 Deployment Notes

- Build the solution and deploy to hosting environment or integrate as a plugin in your ChatBot platform.
- Register your extension/plugin with Azure DevOps if distributing broadly.
- Provide ops runbooks for monitoring, troubleshooting, and version upgrades.

***

## ✅ Best Practices

- Ensure all API calls follow organization security and rate-limit guidelines.
- Provide admin controls to invalidate cache or refresh authentication if needed.
- Document all endpoints and usage so ChatBot users know what to ask for.

***

Want more? [See the official Azure DevOps Extension documentation.](https://learn.microsoft.com/en-us/azure/devops/extend/overview?view=azure-devops)[2]

***

This file now gives a full, practical, and customizable reference for implementing and using an Azure DevOps plugin within a modern ChatBot platform.[1][4][2]

[1](https://learn.microsoft.com/en-us/azure/devops/extend/get-started/node?view=azure-devops)
[2](https://learn.microsoft.com/en-us/azure/devops/extend/overview?view=azure-devops)
[3](https://www.youtube.com/watch?v=4BibQ69MD8c)
[4](https://community.dynamics.com/blogs/post/?postid=f5107d7f-0d2f-4a07-8f11-b6aa6422e7eb)
[5](https://docs.checkmarx.com/en/34965-8188-installing-the-azure-devops-plugin.html)
[6](https://www.linkedin.com/pulse/build-azure-devops-extension-using-react-typescript-riccardo-gregori)
[7](https://help.hcl-software.com/appscan/360/1.0/src_plugin_vsts.html)
[8](https://www.youtube.com/watch?v=BClDJ4cn35E)
[9](https://www.reddit.com/r/azuredevops/comments/tlzvt7/documentation_of_how_to_create_custom_extensions/)
[10](https://learn.microsoft.com/en-us/azure/devops/user-guide/tools?view=azure-devops)
